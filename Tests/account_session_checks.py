"""Focused login/logout/profile/order checks against existing API-smoke fixtures only."""
import argparse, hashlib, hmac, html, http.cookiejar, json, re, ssl, urllib.parse, urllib.request, uuid
from html.parser import HTMLParser
from pathlib import Path

parser = argparse.ArgumentParser()
parser.add_argument('--settings', required=True)
args = parser.parse_args()
settings = json.loads(Path(args.settings).read_text(encoding='utf-8-sig'))
assert settings['database'].startswith('BookUs_ApiSmoke_'), 'Use an existing isolated fixture database.'
email = 'customer@api-smoke.test'
checks = 0

def check(value, name):
    global checks
    assert value, name
    checks += 1
    print('PASS ' + name, flush=True)

class Client:
    def __init__(self, base):
        self.base = base
        self.token = None
        self.opener = urllib.request.build_opener(
            urllib.request.HTTPSHandler(context=ssl.create_default_context()),
            urllib.request.HTTPCookieProcessor(http.cookiejar.CookieJar()))

    def request(self, path, data=None, api=False, method=None):
        headers = {}
        if self.token:
            headers['Authorization'] = 'Bearer ' + self.token
        if data is not None:
            headers['Content-Type'] = 'application/json' if api else 'application/x-www-form-urlencoded'
            data = (json.dumps(data) if api else urllib.parse.urlencode(data)).encode()
        with self.opener.open(urllib.request.Request(self.base + path, data, headers, method=method), timeout=20) as response:
            self.headers = response.headers
            self.path = urllib.parse.urlsplit(response.url).path
            body = response.read().decode()
            return json.loads(body) if api and body else body

    def post(self, path, data, page=None):
        page = page if page is not None else self.request(path.split('?')[0])
        csrf = html.unescape(re.search(r'name="__RequestVerificationToken"[^>]*value="([^"]+)"', page)[1])
        return self.request(path, {**data, '__RequestVerificationToken': csrf})

class Fields(HTMLParser):
    def __init__(self, page):
        super().__init__()
        self.values = {}
        self.feed(page)

    def handle_starttag(self, tag, attrs):
        attrs = dict(attrs)
        if tag == 'input' and 'name' in attrs:
            self.values[attrs['name']] = attrs.get('value', '')

api = Client('https://localhost:7286')
pair = api.request('/api/auth/login', {'email': email, 'password': settings['password']}, api=True)
api.token = pair['accessToken']
web = Client('https://localhost:7486')
try:
    profile = api.request('/api/profile', api=True)
    book = next(book for book in api.request('/api/books?pageSize=100', api=True)['items'] if book['stockQuantity'] > 0)
    api.request('/api/cart/items', {'bookId': book['id'], 'quantity': 1, 'add': False}, api=True, method='PUT')
    cart = api.request('/api/cart', api=True)
    if cart['needsAcknowledgement']:
        api.request('/api/cart/acknowledge', {'reviewToken': cart['reviewToken']}, api=True)
    quote = api.request('/api/checkout/quote', {}, api=True)
    address = profile['addresses'][0]
    order = api.request('/api/orders', {'ticket': quote['ticket'], 'method': 'VNPAY', 'receiverName': address['receiverName'], 'receiverPhone': address['receiverPhone'], 'address': address['address'], 'receiverEmail': email}, api=True)
    payment = api.request(f'/api/orders/{order["id"]}/payment', {}, api=True)
    query = urllib.parse.parse_qs(urllib.parse.urlsplit(payment['paymentUrl']).query)
    # An existing smoke merchant and test secret only; this never calls the VNPAY gateway.
    values = {'vnp_TxnRef': query['vnp_TxnRef'][0], 'vnp_TmnCode': 'SMOKE', 'vnp_Amount': query['vnp_Amount'][0], 'vnp_ResponseCode': '00', 'vnp_TransactionStatus': '00', 'vnp_TransactionNo': str(uuid.uuid4().int % 1000000000000000000 + 1)}
    values['vnp_SecureHash'] = hmac.new(settings['vnpaySecret'].encode(), urllib.parse.urlencode(sorted(values.items())).encode(), hashlib.sha512).hexdigest()
    check(api.request('/api/payments/vnpay/ipn?' + urllib.parse.urlencode(values), api=True)['RspCode'] == '00', 'Isolated fixture payment is accepted; no real gateway call')
    orders = api.request('/api/orders', api=True)
    check(bool(profile['displayName']) and bool(profile['addresses']) and bool(orders['items']), 'Fixture contains a populated profile, address and order history')
    for cycle in range(2):
        web.post('/Account/Login', {'Input.Email': email, 'Input.Password': settings['password']})
        if cycle == 0:
            web.post(f'/Orders/Details/{order["id"]}?handler=Cancel', {'reason': 'Account session regression fixture'})
        detail = api.request(f'/api/orders/{order["id"]}', api=True)
        check(detail['order']['paymentStatus'] == 'Paid' and bool(detail['cancellationRequests']), f'Login {cycle + 1}: paid order and cancellation request are retained')
        page = web.request('/Account/Profile')
        fields = Fields(page).values
        for name, key in [('Email', 'email'), ('DisplayName', 'displayName'), ('Phone', 'phone')]:
            check(fields.get('Profile.' + name) == profile[key], f'Login {cycle + 1}: profile {name} matches API')
        check(all(address['address'] in html.unescape(page) for address in profile['addresses']), f'Login {cycle + 1}: saved addresses remain visible')
        check('no-store' in {part.strip().lower() for part in web.headers.get('Cache-Control', '').split(',')}, f'Login {cycle + 1}: personal page cannot be cached')
        page = web.request('/Orders')
        check(all(order['code'] in html.unescape(page) for order in orders['items']), f'Login {cycle + 1}: own order history remains visible')
        check('no-store' in {part.strip().lower() for part in web.headers.get('Cache-Control', '').split(',')}, f'Login {cycle + 1}: order page cannot be cached')
        web.post('/Account/Logout', {}, page)
        web.request('/Account/Profile')
        check(web.path == '/Account/Login', f'Logout {cycle + 1}: profile requires authentication again')
    check(api.request('/api/profile', api=True) == profile, 'Frontend logout leaves persisted profile and addresses unchanged')
    check(api.request('/api/orders', api=True) == orders, 'Frontend logout leaves persisted order history unchanged')
    staff = Client('https://localhost:7486')
    web.post('/Account/Login', {'Input.Email': email, 'Input.Password': settings['password']})
    staff.post('/Account/Login', {'Input.Email': 'worker@api-smoke.test', 'Input.Password': settings['password']})
    check(Fields(staff.request('/Account/Profile')).values.get('Profile.Email') == 'worker@api-smoke.test', 'Staff browser session has its own identity')
    check(Fields(web.request('/Account/Profile')).values.get('Profile.Email') == email, 'Independent customer session is unaffected by staff login')
    staff.post('/Account/Logout', {}, staff.request('/Account/Profile'))
    check(Fields(web.request('/Account/Profile')).values.get('Profile.Email') == email, 'Staff logout does not clear an independent customer session')
    web.post('/Account/Logout', {}, web.request('/Account/Profile'))
finally:
    api.request('/api/auth/logout', {}, api=True)
print(f'ACCOUNT SESSION CHECKS PASSED: {checks}; existing isolated fixtures; simulated payment only, no real gateway call.')

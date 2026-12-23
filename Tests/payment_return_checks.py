"""Real Frontend -> API checks on BookUs_ApiSmoke_* only. Signed fixtures are not real VNPAY evidence."""
import argparse,datetime,hashlib,hmac,html,http.cookiejar,json,re,ssl,subprocess,urllib.error,urllib.parse,urllib.request,uuid
from pathlib import Path
p=argparse.ArgumentParser();p.add_argument('--settings',required=True);p.add_argument('--output',required=True);a=p.parse_args()
settings=json.loads(Path(a.settings).read_text(encoding='utf-8-sig'));out=Path(a.output);checks=[]
assert re.fullmatch(r'BookUs_ApiSmoke_[A-Za-z0-9_]+',settings['database'])
class RedirectGuard(urllib.request.HTTPRedirectHandler):
    def redirect_request(self,req,fp,code,msg,headers,url):
        if urllib.parse.urlsplit(url).hostname not in {'localhost','127.0.0.1'}:return None
        return super().redirect_request(req,fp,code,msg,headers,url)
class Client:
    def __init__(self,base):
        self.base=base;self.token=None;self.jar=http.cookiejar.CookieJar()
        self.opener=urllib.request.build_opener(RedirectGuard(),urllib.request.HTTPCookieProcessor(self.jar),urllib.request.HTTPSHandler(context=ssl.create_default_context()))
    def request(self,method,path,data=None,expected=200,form=False):
        assert path.startswith('/') and not path.startswith('//')
        headers={'Content-Type':'application/x-www-form-urlencoded' if form else 'application/json'}
        if self.token:headers['Authorization']='Bearer '+self.token
        body=None if data is None else (urllib.parse.urlencode(data).encode() if form else json.dumps(data).encode())
        try:
            with self.opener.open(urllib.request.Request(self.base+path,method=method,data=body,headers=headers),timeout=30) as r:code=r.status;raw=r.read();self.headers=r.headers;self.url=r.geturl()
        except urllib.error.HTTPError as e:code=e.code;raw=e.read();self.headers=e.headers;self.url=e.geturl()
        assert code==expected,f'{method} {path.split("?")[0]} expected {expected}, got {code}'
        try:return json.loads(raw) if raw else None
        except json.JSONDecodeError:return raw.decode()
    def get(self,path):return self.request('GET',path)
    def post(self,path,data,page,expected=200):
        token=html.unescape(re.search(r'name="__RequestVerificationToken"[^>]*value="([^"]+)"',page)[1])
        return self.request('POST',path,{**data,'__RequestVerificationToken':token},expected,True)
    def login(self,email):self.post('/Account/Login',{'Input.Email':email,'Input.Password':settings['password']},self.get('/Account/Login'))
def check(value,name):
    assert value,name
    checks.append(name);print('PASS '+name,flush=True)
def state(page,value):return f'data-state="{value}"' in page
api=Client('https://localhost:7286');api.token=api.request('POST','/api/auth/login',{'email':settings['email'],'password':settings['password']})['accessToken']
buyer=Client('https://localhost:7286');email='return-'+uuid.uuid4().hex[:8]+'@example.test'
buyer.request('POST','/api/auth/register',{'email':email,'password':settings['password'],'confirmPassword':settings['password']},201)
buyer.token=buyer.request('POST','/api/auth/login',{'email':email,'password':settings['password']})['accessToken']
web=Client('https://localhost:7497');web.login(email)
book=api.request('POST','/api/admin/books',{'title':'Payment return fixture '+uuid.uuid4().hex[:6],'originalPrice':20000,'salePrice':20000,'stockQuantity':100})['id']
def create():
    buyer.request('PUT','/api/cart/items',{'bookId':book,'quantity':1},204)
    cart=buyer.get('/api/cart');buyer.request('POST','/api/cart/acknowledge',{'reviewToken':cart['reviewToken']},204)
    quote=buyer.request('POST','/api/checkout/quote',{})
    order=buyer.request('POST','/api/orders',{'receiverName':'Return fixture','receiverPhone':'0900000000','address':'Isolated test only','method':'VNPAY','ticket':quote['ticket']})
    page=web.get('/Orders/PaymentReturn?orderId='+str(order['id']))
    web.post('/Orders/PaymentReturn?handler=Retry',{'orderId':order['id']},page,302)
    check(urllib.parse.urlsplit(web.headers['Location']).hostname=='sandbox.vnpaytest.vn','retry redirects to configured new Sandbox host without visiting gateway')
    transaction=buyer.get(f'/api/orders/{order["id"]}')['transactions'][-1]
    return order,transaction
def callback(order,transaction,response='00',status='00'):
    values={'vnp_TmnCode':'SMOKE','vnp_TxnRef':transaction['merchantReference'],'vnp_Amount':str(int(order['totalAmount']*100)),'vnp_ResponseCode':response,'vnp_TransactionStatus':status,'vnp_TransactionNo':str(800000000+transaction['id'])}
    canonical=urllib.parse.urlencode(sorted(values.items()));values['vnp_SecureHash']=hmac.new(settings['vnpaySecret'].encode(),canonical.encode(),hashlib.sha512).hexdigest()
    return urllib.parse.urlencode(values)
def result(order):return web.get('/Orders/PaymentReturn?orderId='+str(order['id']))
try:
    pending,pt=create();pending_query=callback(pending,pt)
    page=web.get('/Orders/PaymentReturn?'+pending_query)
    check(state(page,'pending') and 'Thanh toán thành công' not in page,'valid browser return alone never settles the pending order')
    check('data-payment-poll' in page and 'Thử lại thanh toán' not in page,'pending active attempt polls and hides retry mutation')
    before=buyer.get(f'/api/orders/{pending["id"]}')
    web.post('/Orders/PaymentReturn?handler=Retry',{'orderId':pending['id']},page)
    check(len(buyer.get(f'/api/orders/{pending["id"]}')['transactions'])==len(before['transactions']),'direct retry POST cannot bypass active-attempt rules')
    check(web.get(f'/Orders/PaymentReturn?handler=Status&orderId={pending["id"]}')['state']=='pending','status endpoint reads the authenticated own-order API')
    check(web.get(f'/Orders/PaymentReturn?handler=Status&orderId={pending["id"]}&reference=wrong')['state']=='unavailable','wrong transaction reference cannot display an unrelated result')
    web.request('POST','/Orders/PaymentReturn?handler=Retry',{'orderId':pending['id']},400,True)
    check(len(buyer.get(f'/api/orders/{pending["id"]}')['transactions'])==len(before['transactions']),'retry without CSRF returns400 and leaves payment attempts unchanged')
    paid,paid_tx=create();paid_query=callback(paid,paid_tx)
    check(api.get('/api/payments/vnpay/ipn?'+paid_query)['RspCode']=='00','isolated signed IPN fixture is accepted; this is not a real bank transaction')
    page=web.get('/Orders/PaymentReturn?'+paid_query)
    check(state(page,'success') and paid['code'] in page and '45.000' in page and 'VNPAY' in page,'success card shows authoritative order code, amount, method and time')
    check('IPN' not in page and 'verified' not in page and 'JWT' not in page,'customer-facing result hides protocol/debug terminology')
    check('Thử lại thanh toán' not in page and 'data-payment-poll' not in page,'paid result neither offers retry nor starts polling')
    stable=buyer.get(f'/api/orders/{paid["id"]}');stock=api.get(f'/api/books/{book}')['stockQuantity']
    for i in range(3):web.get('/Orders/PaymentReturn?'+paid_query)
    web.post('/Orders/PaymentReturn?handler=Retry',{'orderId':paid['id']},page)
    check(buyer.get(f'/api/orders/{paid["id"]}')==stable and api.get(f'/api/books/{book}')['stockQuantity']==stock,'reloads and forged retry after Paid leave payment/order/stock unchanged')
    invalid=web.get(f'/Orders/PaymentReturn?orderId={paid["id"]}&vnp_TxnRef={paid_tx["merchantReference"]}&vnp_SecureHash='+('0'*128))
    check(state(invalid,'unavailable') and paid['code'] not in invalid,'invalid callback remains unavailable even with a valid own order ID')
    failed,failed_tx=create();failed_query=callback(failed,failed_tx,'99','02');api.get('/api/payments/vnpay/ipn?'+failed_query)
    failed_page=web.get('/Orders/PaymentReturn?'+failed_query)
    check(state(failed_page,'failed') and 'Thử lại thanh toán' in failed_page,'failed transaction shows customer copy and an allowed CSRF retry form')
    cancelled,cancel_tx=create();cancel_query=callback(cancelled,cancel_tx,'24','02');api.get('/api/payments/vnpay/ipn?'+cancel_query)
    check(state(web.get('/Orders/PaymentReturn?'+cancel_query),'cancelled') and buyer.get(f'/api/orders/{cancelled["id"]}')['order']['paymentStatus']!='Paid','cancelled transaction never becomes a successful payment')
    other=Client('https://localhost:7497');other.login(settings['email'])
    foreign=other.get('/Orders/PaymentReturn?orderId='+str(paid['id']))
    check(state(foreign,'unavailable') and paid['code'] not in foreign,'another logged-in account cannot retrieve the buyer result')
    check(other.get(f'/Orders/PaymentReturn?handler=Status&orderId={paid["id"]}')['state']=='unavailable','polling preserves ownership and exposes no foreign order')
    anonymous=Client('https://localhost:7497');anonymous.get('/Orders/PaymentReturn?orderId='+str(paid['id']))
    check('/Account/Login' in anonymous.url,'unauthenticated result access challenges through Frontend login')
    missing=web.get('/Orders/PaymentReturn?orderId=9223372036854775807')
    check(state(missing,'unavailable') and 'api_error' not in missing,'missing order renders the recovery card without exception detail')
    context={'cookie':next(c.value for c in web.jar if c.name=='BookUs.Frontend.Session'),'paid':paid['id'],'pending':pending['id'],'failed':failed['id'],'cancelled':cancelled['id'],'pendingIpn':pending_query,'paidCode':paid['code']}
    (out/'browser-context.json').write_text(json.dumps(context),encoding='utf-8')
    subprocess.run(['powershell','-NoProfile','-ExecutionPolicy','Bypass','-File','Tests/PaymentReturnBrowserProbe.ps1','-ContextPath',str((out/'browser-context.json').resolve())],check=True)
    check(True,'actual Edge desktop/mobile states, unbroken code and bounded authenticated polling')
    web.post('/Orders/PaymentReturn?handler=Retry',{'orderId':failed['id']},failed_page,302)
    retry=buyer.get(f'/api/orders/{failed["id"]}')
    check(len(retry['transactions'])==2 and retry['transactions'][-1]['status']=='Pending','explicit retry after failure creates a fresh attempt on the same order only')
finally:
    (out/'payment-return-results.json').write_text(json.dumps({'checksPassed':len(checks),'checks':checks,'database':settings['database'],'realGatewayCalled':False},ensure_ascii=False,indent=2),encoding='utf-8')
print('PAYMENT RETURN CHECKS PASSED:',len(checks))

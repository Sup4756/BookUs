"""Focused checks for purchase permissions, cancellation, cart and community UI fixes.
Requires an existing isolated API-smoke DB, served on the supplied local test ports.
No external VNPAY, AI, or main-database calls.
"""
import argparse, hashlib, hmac, html, http.cookiejar, json, re, ssl, urllib.error, urllib.parse, urllib.request, uuid
from pathlib import Path

p=argparse.ArgumentParser();p.add_argument('--settings',required=True);p.add_argument('--api',required=True);p.add_argument('--frontend',required=True);p.add_argument('--output',required=True);p.add_argument('--export-openapi',action='store_true');args=p.parse_args()
settings=json.loads(Path(args.settings).read_text(encoding='utf-8-sig'))
assert settings['database'].startswith('BookUs_ApiSmoke_')
assert args.api=='https://localhost:7386' and args.frontend=='https://localhost:7586','Reserved isolated test ports required.'
out=Path(args.output);out.mkdir(parents=True,exist_ok=True);checks=[];stamp=uuid.uuid4().hex[:9]
def check(value,name):
    assert value,name
    checks.append(name);print('PASS '+name,flush=True)
class Client:
    def __init__(self,base):
        self.base=base;self.token=None;self.jar=http.cookiejar.CookieJar()
        self.opener=urllib.request.build_opener(urllib.request.HTTPSHandler(context=ssl.create_default_context()),urllib.request.HTTPCookieProcessor(self.jar))
    def request(self,method,path,data=None,status=200,form=False):
        headers={}
        if self.token:headers['Authorization']='Bearer '+self.token
        if data is not None:
            headers['Content-Type']='application/x-www-form-urlencoded' if form else 'application/json'
            data=(urllib.parse.urlencode(data,doseq=True) if form else json.dumps(data)).encode()
        req=urllib.request.Request(self.base+path,data,headers,method=method)
        try:
            with self.opener.open(req,timeout=25) as r:code=r.status;body=r.read();self.url=r.url;self.headers=r.headers
        except urllib.error.HTTPError as e:code=e.code;body=e.read();self.url=e.url;self.headers=e.headers
        assert code==status,f'{method} {path.split("?")[0]}: expected {status}, got {code}'
        if not body:return None
        try:return json.loads(body)
        except json.JSONDecodeError:return body.decode()
    def get(self,path,status=200):return self.request('GET',path,status=status)
    def login(self,email):
        pair=self.request('POST','/api/auth/login',{'email':email,'password':settings['password']});self.token=pair['accessToken']
    def webpost(self,path,data,page=None,status=200):
        page=page if page is not None else self.get(path.split('?')[0])
        csrf=html.unescape(re.search(r'name="__RequestVerificationToken"[^>]*value="([^"]+)"',page)[1])
        return self.request('POST',path,{**data,'__RequestVerificationToken':csrf},status,True)
    def weblogin(self,email):return self.webpost('/Account/Login',{'Input.Email':email,'Input.Password':settings['password']})
def register(label,roles=None):
    email=f'fix-{label}-{stamp}@example.test';client=Client(args.api)
    user=client.request('POST','/api/auth/register',{'email':email,'password':settings['password'],'confirmPassword':settings['password']},201)
    if roles is not None:admin.request('PUT',f'/api/admin/users/{user["id"]}/roles',{'roles':roles,'reason':'Acceptance fixes isolated fixture'},204)
    client.login(email);return client,email,user['id']
def create_order(client,book,method):
    client.request('PUT','/api/cart/items',{'bookId':book,'quantity':1,'add':False},204)
    cart=client.get('/api/cart')
    if cart['needsAcknowledgement']:client.request('POST','/api/cart/acknowledge',{'reviewToken':cart['reviewToken']},204)
    quote=client.request('POST','/api/checkout/quote',{})
    return client.request('POST','/api/orders',{'ticket':quote['ticket'],'method':method,'receiverName':'Acceptance reader','receiverPhone':'0900000000','address':'Isolated test address'})
admin=Client(args.api);admin.login(settings['email'])
customer,email,uid=register('customer');staff,staff_email,staff_id=register('staff',['Staff']);moderator,mod_email,mod_id=register('moderator',['Moderator'])
book=admin.request('POST','/api/admin/books',{'title':'Acceptance fixes '+stamp,'originalPrice':70000,'salePrice':70000,'stockQuantity':50})['id']
check('Purchase.Create' in customer.get('/api/auth/me')['permissions'],'Customer receives the new purchase permission')
for client,label in [(admin,'Admin'),(staff,'Staff'),(moderator,'Moderator')]:
    check('Purchase.Create' not in client.get('/api/auth/me')['permissions'],label+' has no purchase permission by default')
    client.get(f'/api/books/{book}')
    client.get('/api/cart',403);client.request('PUT','/api/cart/items',{'bookId':book,'quantity':1},403)
    client.request('POST','/api/checkout/quote',{},403)
    client.request('POST','/api/orders',{'ticket':'invalid','method':'COD','receiverName':'Test','receiverPhone':'0900000000','address':'Test'},403)
    check(True,label+' can view books but cannot use cart, quote or checkout')
role=admin.request('POST','/api/admin/roles',{'name':'Buyer-'+stamp,'permissions':['Purchase.Create'],'reason':'Dynamic purchase test'})
admin.request('PUT',f'/api/admin/users/{staff_id}/roles',{'roles':['Buyer-'+stamp],'reason':'Custom buyer fixture'},204);staff.login(staff_email)
check('Purchase.Create' in staff.get('/api/auth/me')['permissions'] and staff.get('/api/cart') is not None,'A custom role grants purchasing without code changes or restart')
custom_web=Client(args.frontend);custom_web.weblogin(staff_email)
check(re.search(r'<form[^>]*handler=BuyNow',custom_web.get(f'/Books/Details/{book}')) is not None,'A custom purchasing role exposes the purchase UI')
version=admin.get('/api/admin/roles/'+role['id'])['version']
admin.request('PUT','/api/admin/roles/'+role['id'],{'name':'Buyer-'+stamp,'version':version,'permissions':[],'reason':'Revoke purchasing live'})
staff.get('/api/cart',403);check('Purchase.Create' not in staff.get('/api/auth/me')['permissions'],'Purchase revocation takes effect with the existing JWT')
page=custom_web.get(f'/Books/Details/{book}')
check(not re.search(r'<form[^>]*handler=(?:BuyNow|AddToCart)',page),'Purchase revocation hides actions with the existing Frontend cookie')
custom_web.webpost(f'/Books/Details/{book}?handler=BuyNow',{'qty':1},page,403)
check(True,'A prior Frontend cookie cannot bypass purchase revocation')
admin.request('PUT',f'/api/admin/users/{staff_id}/roles',{'roles':['Staff'],'reason':'Restore staff fixture'},204);staff.login(staff_email)
duplicate=customer.request('POST','/api/auth/register',{'email':email,'password':settings['password'],'confirmPassword':settings['password']},400)
check(duplicate['title']=='Đã tồn tại tài khoản gắn với email này' and duplicate['code']=='email_exists','Duplicate registration has the requested Vietnamese message')
guest=Client(args.frontend)
page=guest.webpost('/Account/Register',{'Input.Email':email,'Input.Password':settings['password'],'Input.ConfirmPassword':settings['password']})
check('Đã tồn tại tài khoản gắn với email này' in html.unescape(page) and 'DuplicateUserName' not in page,'Registration UI displays the friendly duplicate-email message')
guest.webpost(f'/Books/Details/{book}?handler=BuyNow',{'qty':2})
guest.webpost(f'/Books/Details/{book}?handler=AddToCart',{'qty':1})
guest.weblogin(email)
before=customer.get('/api/cart')['items'];qty=next(x['quantity'] for x in before if x['bookId']==book)
guest.webpost(f'/Books/Details/{book}?handler=BuyNow',{'qty':4})
check(qty==3 and next(x['quantity'] for x in customer.get('/api/cart')['items'] if x['bookId']==book)==3 and urllib.parse.urlsplit(guest.url).path=='/Cart','Buy Now adds an absent book, preserves existing quantity and opens the cart')
order=create_order(customer,book,'VNPAY');oid=order['id']
guest.webpost(f'/Orders/Details/{oid}?handler=Cancel',{'reason':'Cancellation pending fixture'})
rejected=customer.request('POST',f'/api/orders/{oid}/payment',{},409)
detail=customer.get(f'/api/orders/{oid}')
check(rejected['code']=='cancellation_pending' and not detail['transactions'],'Pending cancellation blocks new payment without creating a transaction')
page=guest.get(f'/Orders/Details/{oid}')
check(not re.search(r'<form[^>]*handler=Pay',page),'Order UI hides payment while cancellation is pending')
page=guest.get(f'/Orders/PaymentReturn?orderId={oid}')
check('handler=Retry' not in page,'PaymentReturn hides retry while cancellation is pending')
cancel=next(x for x in admin.get('/api/admin/cancellation-requests') if x['orderId']==oid)
admin.request('POST',f'/api/admin/cancellation-requests/{cancel["id"]}/decision',{'accept':False,'reason':'Continue fixture order'},204)
check(re.search(r'<form[^>]*handler=Pay',guest.get(f'/Orders/Details/{oid}')) is not None,'Rejected cancellation restores payment for an eligible order')
payment=customer.request('POST',f'/api/orders/{oid}/payment',{})
query=urllib.parse.parse_qs(urllib.parse.urlsplit(payment['paymentUrl']).query)
customer.request('POST',f'/api/orders/{oid}/cancellation-requests',{'reason':'Pending while prior payment completes'},204)
values={'vnp_TxnRef':query['vnp_TxnRef'][0],'vnp_TmnCode':'SMOKE','vnp_Amount':query['vnp_Amount'][0],'vnp_ResponseCode':'00','vnp_TransactionStatus':'00','vnp_TransactionNo':str(uuid.uuid4().int%1000000000000000000+1)}
values['vnp_SecureHash']=hmac.new(settings['vnpaySecret'].encode(),urllib.parse.urlencode(sorted(values.items())).encode(),hashlib.sha512).hexdigest()
check(customer.get('/api/payments/vnpay/ipn?'+urllib.parse.urlencode(values))['RspCode']=='00' and customer.get(f'/api/orders/{oid}')['order']['paymentStatus']=='Paid','An already initiated payment IPN is still processed during pending cancellation; synthetic isolated fixture only')
cod=create_order(customer,book,'COD')
for state in ['Preparing','Shipping','Completed']:
    version=admin.get(f'/api/admin/orders/{cod["id"]}')['order']['version']
    admin.request('POST',f'/api/admin/orders/{cod["id"]}/status',{'version':version,'next':state,'confirmCod':True,'reason':'Complete review fixture'},204)
customer.request('PUT',f'/api/books/{book}/review',{'rating':5,'content':'Acceptance review '+stamp},204)
review=customer.get(f'/api/books/{book}/reviews')['items'][0]['id']
customer.request('POST',f'/api/books/{book}/comments',{'reviewId':review,'content':'Root '+stamp},204)
root=customer.get(f'/api/books/{book}/reviews')['comments'][0]['id']
moderator.request('POST',f'/api/books/{book}/comments',{'reviewId':review,'replyToCommentId':root,'content':'Reply '+stamp},204)
reply=next(x['id'] for x in customer.get(f'/api/books/{book}/reviews')['comments'] if x['parentCommentId']==root)
customer.request('POST',f'/api/books/{book}/comments',{'reviewId':review,'replyToCommentId':reply,'content':'Reply to reply '+stamp},204)
data=customer.get(f'/api/books/{book}/reviews')
check(all(x['parentCommentId']==root for x in data['comments'] if x['id']!=root),'Replies and replies-to-replies remain exactly one level deep')
report=customer.request('POST','/api/reports',{'bookId':book,'kind':'comment','targetId':root,'reasonCode':'Spam'},400)
check(report['code']=='self_report_not_allowed','Backend rejects reporting your own comment')
moderator.request('POST','/api/reports',{'bookId':book,'kind':'comment','targetId':root,'reasonCode':'Spam'},204)
check(any(x['commentId']==root for x in moderator.get('/api/reports')),'Another user can still report a comment')
page=guest.get(f'/Books/Details/{book}')
root_html=re.search(r'<article id="comment-'+str(root)+r'".*?</article>',page,re.S)[0]
reply_html=re.search(r'<article id="comment-'+str(reply)+r'".*?</article>',page,re.S)[0]
check('Báo cáo bình luận' not in html.unescape(root_html) and 'Báo cáo bình luận' in html.unescape(reply_html),'UI hides only self-report and retains reporting other comments')
check('class="ui-comment-replies"' in page,'Replies render inside the indented replies container')
check(re.search(r'<details class="review-editor">',page) is not None and 'Sửa đánh giá của tôi' in html.unescape(page),'Own review editing starts in a closed disclosure')
check('<details><summary>Báo cáo đánh giá</summary>' in html.unescape(page),'Review reporting starts in a closed disclosure')
baseline=data['bookLikes']
guest.webpost(f'/Books/Details/{book}?handler=Like',{'kind':'book','targetId':book,'liked':'true'})
data=customer.get(f'/api/books/{book}/reviews')
check(data['bookLikes']==baseline+1 and data['bookLiked'] and urllib.parse.urlsplit(guest.url).fragment=='book-likes','Book like changes the count, state and return anchor')
check('Bỏ thích sách' in html.unescape(guest.get(f'/Books/Details/{book}')),'Book like button reflects the current user state')
guest.webpost(f'/Books/Details/{book}?handler=Like',{'kind':'book','targetId':book,'liked':'false'})
check(customer.get(f'/api/books/{book}/reviews')['bookLikes']==baseline,'Unlike removes the book like')
guest.webpost(f'/Books/Details/{book}?handler=Like',{'kind':'comment','targetId':reply,'liked':'true'})
data=customer.get(f'/api/books/{book}/reviews');liked=next(x for x in data['comments'] if x['id']==reply)
check(liked['liked'] and liked['likes']==1 and urllib.parse.urlsplit(guest.url).fragment==f'comment-{reply}','Comment like updates state and returns to the comment, not the page top')
guest.webpost(f'/Books/Details/{book}?handler=Like',{'kind':'comment','targetId':reply,'liked':'false'})
check(not next(x for x in customer.get(f'/api/books/{book}/reviews')['comments'] if x['id']==reply)['liked'],'Comment unlike is reflected in API state')
visual={'book':book,'review':review,'root':root,'reply':reply,'customer':[]}
for cookie in guest.jar:visual['customer'].append({'name':cookie.name,'value':cookie.value,'url':args.frontend})
for label,account,path in [('admin',settings['email'],'/Admin/Roles'),('staff',staff_email,'/Admin/Orders'),('moderator',mod_email,'/Moderation/Queue')]:
    web=Client(args.frontend);web.weblogin(account)
    page=web.get(path)
    check('admin-nav admin-sidebar__nav' in page,label+' sidebar uses existing styled navigation')
    check('admin-toolbar' in page and 'Về trang chủ BookUs' in html.unescape(page) and '/Account/Profile' in page,label+' retains account menu and home link')
    page=web.get(f'/Books/Details/{book}')
    check(not re.search(r'<form[^>]*handler=(?:BuyNow|AddToCart)',page),label+' public book page has no purchase actions')
    web.webpost(f'/Books/Details/{book}?handler=BuyNow',{'qty':1},page,403)
    visual[label]=[{'name':c.name,'value':c.value,'url':args.frontend} for c in web.jar]
(out/'visual-fixtures.json').write_text(json.dumps(visual),encoding='utf-8')
(out/'checks.json').write_text(json.dumps({'checksPassed':len(checks),'checks':checks,'database':settings['database'],'mainDatabaseModified':False,'gatewayCalled':False},ensure_ascii=False,indent=2),encoding='utf-8')
if args.export_openapi:
    spec=admin.get('/openapi/v1.json')
    for server in spec.get('servers',[]):server['url']=server['url'].replace(':7386',':7286')
    Path('docs/openapi/bookus-api-v1.json').write_text(json.dumps(spec,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
print(f'ACCEPTANCE FIXES CHECKS PASSED: {len(checks)}; existing isolated DB; no real gateway call.')

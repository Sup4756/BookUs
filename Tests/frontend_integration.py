"""Real Razor Frontend -> HTTP Backend integration; isolated SQL fixture only."""
import argparse,base64,datetime,hashlib,hmac,html,http.cookiejar,json,re,ssl,subprocess,time,urllib.error,urllib.parse,urllib.request,uuid
from pathlib import Path
p=argparse.ArgumentParser();p.add_argument('--settings',required=True);p.add_argument('--output',required=True);a=p.parse_args()
settings=json.loads(Path(a.settings).read_text(encoding='utf-8-sig'));out=Path(a.output);checks=[]
assert re.fullmatch(r'BookUs_ApiSmoke_[A-Za-z0-9_]+',settings['database'])
class Client:
    def __init__(self,base):
        self.base=base;self.token=None;self.refresh=None;self.expires=0;self.jar=http.cookiejar.CookieJar();self.opener=urllib.request.build_opener(urllib.request.HTTPSHandler(context=ssl.create_default_context()),urllib.request.HTTPCookieProcessor(self.jar),RedirectGuard())
    def request(self,method,path,data=None,status=200,form=False,raw=None,content_type=None):
        if self.token and self.refresh and path!='/api/auth/refresh' and time.time()>self.expires-10:
            pair=self.request('POST','/api/auth/refresh',{'refreshToken':self.refresh});self.set_pair(pair)
        headers={'Content-Type':content_type or ('application/x-www-form-urlencoded' if form else 'application/json')}
        if self.token:headers['Authorization']='Bearer '+self.token
        body=raw if raw is not None else (None if data is None else (urllib.parse.urlencode(data,doseq=True).encode() if form else json.dumps(data).encode()))
        try:
            with self.opener.open(urllib.request.Request(self.base+path,data=body,headers=headers,method=method),timeout=90) as r:code=r.status;raw=r.read();self.url=r.geturl();self.headers=r.headers
        except urllib.error.HTTPError as e:code=e.code;raw=e.read();self.url=e.geturl();self.headers=e.headers
        assert code==status,f'{method} {path.split("?")[0]} expected{status}, got{code}; '+raw.decode(errors='replace')[:200]
        try:return json.loads(raw) if raw else None
        except (json.JSONDecodeError,UnicodeDecodeError):return raw.decode(errors='replace')
    def get(self,path,status=200):return self.request('GET',path,status=status)
    def set_pair(self,pair):
        self.token=pair['accessToken'];self.refresh=pair['refreshToken'];self.expires=datetime.datetime.fromisoformat(pair['expiresAt'].replace('Z','+00:00')).timestamp()
        payload=self.token.split('.')[1];self.sid=json.loads(base64.urlsafe_b64decode(payload+'='*(-len(payload)%4)))['sid']
    def login_api(self,email):self.set_pair(self.request('POST','/api/auth/login',{'email':email,'password':settings['password']}))
    def post(self,path,data,page=None,status=200):
        if page is None:page=self.get(path.split('?')[0])
        match=re.search(r'name="__RequestVerificationToken"[^>]*value="([^"]+)"',page);assert match,'CSRF field missing'
        return self.request('POST',path,{**data,'__RequestVerificationToken':html.unescape(match[1])},status,True)
    def login(self,email):return self.post('/Account/Login',{'Input.Email':email,'Input.Password':settings['password']})
    def upload(self,path,fields,page):
        csrf=html.unescape(re.search(r'name="__RequestVerificationToken"[^>]*value="([^"]+)"',page)[1]);boundary='frontend-'+uuid.uuid4().hex;parts=[]
        for key,value in {**fields,'__RequestVerificationToken':csrf}.items():
            for item in value if isinstance(value,list) else [value]:parts.append((f'--{boundary}\r\nContent-Disposition: form-data; name="{key}"\r\n\r\n{item}\r\n').encode())
        image=base64.b64decode('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+/l1sAAAAASUVORK5CYII=')
        parts.append((f'--{boundary}\r\nContent-Disposition: form-data; name="CoverFile"; filename="cover.png"\r\nContent-Type: image/png\r\n\r\n').encode()+image+f'\r\n--{boundary}--\r\n'.encode())
        return self.request('POST',path,raw=b''.join(parts),content_type='multipart/form-data; boundary='+boundary)
def check(value,name):assert value,name;checks.append(name);print('PASS '+name,flush=True)
def register():
    email='frontend-'+uuid.uuid4().hex[:9]+'@example.test';web=Client('https://localhost:7486')
    web.post('/Account/Register',{'Input.Email':email,'Input.Password':settings['password'],'Input.ConfirmPassword':settings['password']})
    return web,email
class RedirectGuard(urllib.request.HTTPRedirectHandler):
    def redirect_request(self,request,fp,code,message,headers,url):
        if urllib.parse.urlsplit(url).hostname not in {'localhost','127.0.0.1'}:raise urllib.error.HTTPError(url,code,message,headers,fp)
        return super().redirect_request(request,fp,code,message,headers,url)
api=Client('https://localhost:7286');api.login_api(settings['email']);admin=Client('https://localhost:7486');admin.login(settings['email'])
book_input={'title':'Frontend end-to-end '+uuid.uuid4().hex[:6],'originalPrice':120000,'salePrice':100000,'stockQuantity':20}
try:
    suffix=uuid.uuid4().hex[:6];author_name='UI Author '+suffix;publisher_name='UI Publisher '+suffix;category_name='UI Category '+suffix
    admin.post('/Admin/Partners?handler=Author&tab=authors',{'Input.Name':author_name,'Input.Bio':'Author created from Razor'},admin.get('/Admin/Partners?tab=authors'))
    admin.post('/Admin/Partners?handler=Publisher&tab=publishers',{'Input.Name':publisher_name},admin.get('/Admin/Partners?tab=publishers'))
    admin.post('/Admin/Categories?handler=Create',{'Input.Name':category_name},admin.get('/Admin/Categories'))
    author=next(x for x in api.get('/api/authors') if x['fullName']==author_name)['id'];publisher=next(x for x in api.get('/api/publishers') if x['name']==publisher_name)['id'];category=next(x for x in api.get('/api/categories') if x['name']==category_name)['id']
    book_input.update({'selectedAuthorIds':[author],'selectedCategoryIds':[category],'publisherId':publisher})
    admin.post('/Admin/Books/Create',{'Input.Title':book_input['title'],'Input.OriginalPrice':120000,'Input.SalePrice':100000,'Input.StockQuantity':20,'Input.IsForSale':'true','Input.SelectedAuthorIds':[author],'Input.SelectedCategoryIds':[category],'Input.PublisherId':publisher})
    book=api.get('/api/books?q='+urllib.parse.quote(book_input['title']))['items'][0]['id']
    check(urllib.parse.urlsplit(admin.url).path.endswith('/'+str(book)),'catalog creation through Razor writes via the API and redirects to saved book')
    detail=admin.get(f'/Books/Details/{book}');check(author_name in detail and publisher_name in detail and category_name in detail,'authors, publishers, categories and book relations are created through frontend API forms')
    admin.post('/Admin/Categories?handler=Delete',{'id':category},admin.get('/Admin/Categories'));admin.post('/Admin/Partners?handler=DeleteAuthor&tab=authors',{'id':author},admin.get('/Admin/Partners?tab=authors'))
    check(any(x['id']==category for x in api.get('/api/categories')) and any(x['id']==author for x in api.get('/api/authors')),'linked catalog relationships remain protected when deleted through frontend forms')
    for path in ['/','/Books','/Categories','/Account/Profile','/Admin/Books','/Admin/Books/Edit/'+str(book),'/Admin/Categories','/Admin/Partners?tab=authors','/Admin/Partners?tab=publishers','/Admin/Accounts','/Admin/Roles','/Admin/Orders','/Moderation/Queue','/Reports','/Learn']:
        page=admin.get(path);assert isinstance(page,str) and '<html' in page.lower(),path
    check(True,'all mandatory frontend areas render against the live Backend, including moderation')
    unknown=admin.get('/Admin/Books/Edit/2147483647',404);check('not_found' in unknown,'404 API faults remain safe frontend404')
    other=Client('https://localhost:7486');guest=Client('https://localhost:7486')
    page=guest.get('/Books/Details/'+str(book));guest.post('/Books/Details/'+str(book)+'?handler=AddToCart',{'qty':1},page)
    check(book_input['title'] in guest.get('/Cart') and book_input['title'] not in other.get('/Cart'),'guest carts and server-side visitor sessions are isolated')
    guest.request('POST','/Cart',{'bookId':book,'quantity':2},400,True)
    check(api.get('/api/books/'+str(book))['stockQuantity']==20,'CSRF rejects a mutation without a token')
    buyer_email='buyer-'+uuid.uuid4().hex[:9]+'@example.test'
    guest.post('/Account/Register',{'Input.Email':buyer_email,'Input.Password':settings['password'],'Input.ConfirmPassword':settings['password']})
    buyer=guest;check(book_input['title'] in buyer.get('/Cart'),'registration/login preserves the guest cart and merges it through the API')
    user=api.get('/api/admin/users?q='+urllib.parse.quote(buyer_email))['items'][0]['id']
    buyer_api=Client('https://localhost:7286');buyer_api.login_api(buyer_email)
    no_purchase=buyer.get('/Books/Details/'+str(book));check('name="rating"' not in no_purchase,'review form is unavailable before a completed purchase')
    book_input['salePrice']=90000;api.request('PUT',f'/api/admin/books/{book}',book_input,204)
    page=buyer.get('/Cart');buyer.post('/Cart',{'bookId':book,'quantity':2},page);page=buyer.get('/Cart')
    check('name="reviewToken"' in page and 'Giá đã đổi' in html.unescape(page) and buyer_api.get('/api/cart')['needsAcknowledgement'],'price warning survives frontend quantity edits and requires an explicit acknowledgement')
    buyer.post('/Cart',{'bookId':book,'quantity':'not-a-number'},page,400)
    check(buyer_api.get('/api/cart')['items'][0]['quantity']==2,'invalid numeric form input is rejected instead of silently becoming quantity0')
    buyer.get('/Checkout');check(urllib.parse.urlsplit(buyer.url).path=='/Cart','direct frontend checkout cannot bypass an unreviewed cart')
    old=html.unescape(re.search(r'name="reviewToken" value="([^"]+)"',page)[1]);book_input['salePrice']=80000;api.request('PUT',f'/api/admin/books/{book}',book_input,204)
    buyer.post('/Cart?handler=Acknowledge',{'reviewToken':old},page);page=buyer.get('/Cart');check('name="reviewToken"' in page,'stale acknowledgement does not silently accept another price')
    current=html.unescape(re.search(r'name="reviewToken" value="([^"]+)"',page)[1]);buyer.post('/Cart?handler=Acknowledge',{'reviewToken':current},page)
    buyer.post('/Account/Profile?handler=Address',{'Address.ReceiverName':'Frontend Buyer','Address.ReceiverPhone':'0900000000','Address.Address':'API-only test address','Address.IsDefault':'true'},buyer.get('/Account/Profile'))
    buyer.post('/Account/Profile?handler=Address',{'Address.ReceiverName':'Browser Buyer','Address.ReceiverPhone':'0900000001','Address.Address':'Browser address','Address.IsDefault':'false'},buyer.get('/Account/Profile'))
    browser_context=out/'browser-context.json';browser_context.write_text(json.dumps({'cookie':next(c.value for c in buyer.jar if c.name=='BookUs.Frontend.Session')}),encoding='utf-8')
    subprocess.run(['powershell','-NoProfile','-ExecutionPolicy','Bypass','-File','Tests/FrontendBrowserProbe.ps1','-ContextPath',str(browser_context.resolve())],check=True)
    check(json.loads((out/'browser-results.json').read_text(encoding='utf-8-sig'))['savedAddressSelection'],'real browser selects a saved address and renders desktop/mobile layouts')
    page=buyer.get('/Checkout');ticket=html.unescape(re.search(r'name="Input.Ticket"[^>]*value="([^"]+)"',page)[1])
    check('API-only test address' in html.unescape(page) and '185' in page,'checkout loads saved addresses, server quote, fee and review summary')
    payload={'Input.Ticket':ticket,'Input.ReceiverName':'Frontend Buyer','Input.ReceiverPhone':'0900000000','Input.Address':'API-only test address','Input.Method':'COD'}
    api.request('POST',f'/api/admin/books/{book}/inventory',{'delta':-1,'reason':'changed after frontend ticket'},204)
    before_total=buyer_api.get('/api/orders')['total'];buyer.post('/Checkout',payload,page)
    check(urllib.parse.urlsplit(buyer.url).path=='/Cart' and buyer_api.get('/api/orders')['total']==before_total,'frontend POST with a ticket whose stock changed is rejected without creating an order')
    page=buyer.get('/Cart');current=html.unescape(re.search(r'name="reviewToken" value="([^"]+)"',page)[1]);buyer.post('/Cart?handler=Acknowledge',{'reviewToken':current},page);page=buyer.get('/Checkout');payload['Input.Ticket']=html.unescape(re.search(r'name="Input.Ticket"[^>]*value="([^"]+)"',page)[1]);stock_before=api.get(f'/api/books/{book}')['stockQuantity']
    buyer.post('/Checkout',payload,page);order_id=int(urllib.parse.urlsplit(buyer.url).path.split('/')[-1]);order=buyer_api.get(f'/api/orders/{order_id}')['order']
    buyer.post('/Checkout',payload,page)
    check(int(urllib.parse.urlsplit(buyer.url).path.split('/')[-1])==order_id and order['totalAmount']==185000 and order['items'][0]['quantity']==2 and order['addressSnapshot']=='API-only test address' and api.get(f'/api/books/{book}')['stockQuantity']==stock_before-2,'COD checkout uses server totals/address snapshot and a duplicate frontend POST decrements stock once')
    page=buyer.get(f'/Orders/Details/{order_id}');eta_from=datetime.datetime.fromisoformat(order['estimatedDeliveryFromUtc'].replace('Z','+00:00')).strftime('%d/%m/%Y');eta_to=datetime.datetime.fromisoformat(order['estimatedDeliveryToUtc'].replace('Z','+00:00')).strftime('%d/%m/%Y');check('Thời gian giao hàng ước tính' in html.unescape(page) and eta_from in page and eta_to in page,'order details render both server ETA dates')
    stale=admin.post('/Admin/Orders?handler=Move',{'id':order_id,'version':-1,'next':'Preparing'},admin.get('/Admin/Orders'))
    check('stale_version' in stale and buyer_api.get(f'/api/orders/{order_id}')['order']['orderStatus']=='Pending','frontend409 shows the stale version and does not automatically retry the mutation')
    for target in ['Preparing','Shipping','Completed']:
        version=buyer_api.get(f'/api/orders/{order_id}')['order']['version'];admin.post('/Admin/Orders?handler=Move',{'id':order_id,'version':version,'next':target,'confirmCod':'true','reason':'frontend test'},admin.get('/Admin/Orders'))
    check(buyer_api.get(f'/api/orders/{order_id}')['order']['orderStatus']=='Completed','staff processing through Razor completes the COD order with receipt')
    page=buyer.get('/Books/Details/'+str(book));check('name="rating"' in page,'completed buyer is offered the review form')
    buyer.post(f'/Books/Details/{book}?handler=Review',{'rating':5,'content':'Frontend verified review'},page)
    review=buyer_api.get(f'/api/books/{book}/review')['id'];check(any(x['id']==review for x in api.get(f'/api/books/{book}/reviews')['items']),'review submitted through the frontend is public and verified by the Backend')
    check(book_input['title'] in buyer.get('/Books?'+urllib.parse.urlencode({'q':author_name,'categoryId':category,'minRating':4.5,'sort':'rating'})),'author/category/rating filters operate on complete API results, with no mock totals')
    buyer.post(f'/Books/Details/{book}?handler=Like',{'kind':'review','targetId':review,'liked':'true'});buyer.post(f'/Books/Details/{book}?handler=Like',{'kind':'review','targetId':review,'liked':'false'})
    buyer.post(f'/Books/Details/{book}?handler=Comment',{'reviewId':review,'content':'Frontend comment'})
    comment=api.get(f'/api/books/{book}/reviews')['comments'][-1]['id'];buyer.post(f'/Books/Details/{book}?handler=Comment',{'reviewId':review,'replyToCommentId':comment,'content':'Frontend reply'})
    check(len(api.get(f'/api/books/{book}/reviews')['comments'])==2,'like/unlike, comment and one-level reply operate through API calls')
    reporter,reporter_email=register();reporter.post(f'/Books/Details/{book}?handler=Report',{'kind':'review','targetId':review,'reasonCode':'Spam','description':'Frontend moderation test'})
    report=next(x for x in api.get('/api/moderation/reports') if x['reviewId']==review)
    admin.post('/Moderation/Queue?handler=Decide',{'reportId':report['id'],'version':report['version'],'decision':'hide','reason':'must deny pending without Handle'},admin.get('/Moderation/Queue'),403)
    moderator,moderator_email=register();moderator_id=api.get('/api/admin/users?q='+urllib.parse.quote(moderator_email))['items'][0]['id'];moderator_role='ReviewRole_'+uuid.uuid4().hex[:8]
    admin.post('/Admin/Roles?handler=Save',{'name':moderator_role,'permissions':['Report.ReadQueue','Report.Handle'],'reason':'frontend pending moderator'},admin.get('/Admin/Roles'))
    admin.post('/Admin/Roles?handler=Membership',{'userId':moderator_id,'roles':[moderator_role],'reason':'frontend pending moderator'},admin.get('/Admin/Roles'));moderator.login(moderator_email)
    moderator.post('/Moderation/Queue?handler=Decide',{'reportId':report['id'],'version':report['version'],'decision':'hide','reason':'Frontend hide test'},moderator.get('/Moderation/Queue'))
    check(not api.get(f'/api/books/{book}/reviews')['items'] and 'Resolved' in reporter.get('/Reports'),'moderation remains enabled, hides public content and updates own report status')
    worker,worker_email=register();worker_id=api.get('/api/admin/users?q='+urllib.parse.quote(worker_email))['items'][0]['id']
    role_name='RazorRole_'+uuid.uuid4().hex[:8];permissions=['Catalog.Manage','Inventory.Adjust','Order.Read','Order.Process']
    admin.post('/Admin/Roles?handler=Save',{'name':role_name,'permissions':permissions,'reason':'frontend custom role'},admin.get('/Admin/Roles'))
    role=next(x for x in api.get('/api/admin/roles') if x['name']==role_name)
    admin.post('/Admin/Roles?handler=Membership',{'userId':worker_id,'roles':[role_name],'reason':'frontend membership'},admin.get('/Admin/Roles'));worker.login(worker_email)
    worker.get('/Admin/Books');worker.get('/Admin/Orders');worker.get('/Admin/Accounts',403)
    check(True,'a role created and assigned through the frontend works without a fixed role name or restart')
    permissions.remove('Catalog.Manage');admin.post('/Admin/Roles?handler=Save',{'id':role['id'],'name':role_name,'version':role['version'],'permissions':permissions,'reason':'revoke live catalog'},admin.get('/Admin/Roles'))
    page=worker.get(f'/Admin/Books/Edit/{book}');worker.post(f'/Admin/Books/Edit/{book}',{'Input.Title':'Must not change','Input.SalePrice':1,'Input.OriginalPrice':1},page,403)
    worker.post('/Admin/Books?handler=SoftDelete',{'id':book},worker.get('/Admin/Books'),403)
    check(api.get(f'/api/books/{book}')['title']==book_input['title'],'old frontend session cannot edit or hide books after Catalog.Manage revocation')
    page=worker.get(f'/Admin/Books/Edit/{book}');worker.post(f'/Admin/Books/Edit/{book}?handler=Adjust',{'delta':1,'reason':'inventory only'},page)
    check(api.get(f'/api/books/{book}')['stockQuantity']==stock_before-1,'Inventory.Adjust remains independent from revoked Catalog.Manage')
    worker.post('/Account/Logout',{},worker.get('/Account/Profile'));worker.login(worker_email)
    page=worker.get(f'/Admin/Books/Edit/{book}');worker.post(f'/Admin/Books/Edit/{book}',{'Input.Title':'Still denied'},page,403)
    check(api.get(f'/api/books/{book}')['title']==book_input['title'],'logging in again cannot restore a revoked permission')
    admin.post('/Admin/Roles?handler=Membership',{'userId':worker_id,'roles':[],'reason':'revoke all memberships'},admin.get('/Admin/Roles'));worker.get('/Admin/Books')
    check(urllib.parse.urlsplit(worker.url).path=='/Account/Login','membership/session revocation ends an existing frontend login')
    admin.post('/Admin/Accounts?handler=Lock',{'id':worker_id,'locked':'true','reason':'Frontend lock audit'},admin.get('/Admin/Accounts'));worker.login(worker_email)
    check(api.get('/api/admin/users/'+worker_id)['user']['isLocked'] and urllib.parse.urlsplit(worker.url).path=='/Account/Login' and any(x['reason']=='Frontend lock audit' for x in api.get('/api/admin/account-audit')),'account lock through the frontend prevents login and has a server audit record')
    admin.post('/Admin/Accounts?handler=Lock',{'id':worker_id,'locked':'false','reason':'Frontend unlock'},admin.get('/Admin/Accounts'))
    page=buyer.get('/Books/Details/'+str(book));assert all(secret not in page for secret in [settings['jwtSigningKey'],settings['vnpaySecret']])
    cookies=[c for c in buyer.jar if c.name=='BookUs.Frontend.Session'];check(len(cookies)==1 and cookies[0].secure and 'httponly' in {key.lower() for key in cookies[0]._rest} and re.fullmatch('[A-F0-9]{64}',cookies[0].value),'browser holds an isolated HttpOnly/Secure opaque session cookie, not a JWT')
    check('https://nodetrail.example.test/' in buyer.get('/Learn'),'Learn keeps the configured external AI entry without running AI')
    empty_input={**book_input,'title':'Unavailable '+uuid.uuid4().hex[:6],'stockQuantity':0};unavailable=api.request('POST','/api/admin/books',empty_input)['id']
    page=buyer.get(f'/Books/Details/{unavailable}')
    check(api.get(f'/api/books/{unavailable}')['stockQuantity']==0 and not re.search(r'<form[^>]*action="[^\"]*Details/'+str(unavailable)+r'[^\"]*(AddToCart|BuyNow)',page) and not re.search(r'<input[^>]*name="qty"',page),'II.3.3 unavailable book has no purchase forms or quantity controls')
    admin.post('/Admin/Books?handler=SoftDelete',{'id':unavailable},admin.get('/Admin/Books'));api.get(f'/api/books/{unavailable}',404);admin.post('/Admin/Books?handler=Restore',{'id':unavailable},admin.get('/Admin/Books'))
    check(api.get(f'/api/books/{unavailable}')['stockQuantity']==0,'authorized hide and restore operate through the frontend without changing stock')
    upload_fields={'Input.Title':book_input['title'],'Input.OriginalPrice':120000,'Input.SalePrice':80000,'Input.IsForSale':'true','Input.SelectedAuthorIds':[author],'Input.SelectedCategoryIds':[category],'Input.PublisherId':publisher}
    admin.upload(f'/Admin/Books/Edit/{book}',upload_fields,admin.get(f'/Admin/Books/Edit/{book}'));cover=api.get(f'/api/books/{book}')['coverImageUrl'];page=buyer.get(f'/Books/Details/{book}')
    with urllib.request.urlopen('https://localhost:7286'+cover,context=ssl.create_default_context()) as image:valid_image=image.status==200 and image.headers['Content-Type'].startswith('image/')
    check(valid_image and 'https://localhost:7286'+cover in page,'frontend metadata/cover upload uses the API and cover URLs resolve against API origin')
    buyer.post(f'/Books/Details/{book}?handler=AddToCart',{'qty':1},buyer.get(f'/Books/Details/{book}'));page=buyer.get('/Checkout');ticket=html.unescape(re.search(r'name="Input.Ticket"[^>]*value="([^"]+)"',page)[1])
    buyer.post('/Checkout',{**payload,'Input.Ticket':ticket,'Input.Method':'VNPAY'},page,302)
    payment_url=buyer.headers['Location'];query=urllib.parse.parse_qs(urllib.parse.urlsplit(payment_url).query);reference=query['vnp_TxnRef'][0]
    vnp_order=buyer_api.get('/api/orders')['items'][0];before=buyer_api.get(f'/api/orders/{vnp_order["id"]}')['order']['paymentStatus']
    values={'vnp_TxnRef':reference,'vnp_TmnCode':'SMOKE','vnp_Amount':query['vnp_Amount'][0],'vnp_ResponseCode':'00','vnp_TransactionStatus':'00'}
    encoded=urllib.parse.urlencode(sorted(values.items()));values['vnp_SecureHash']=hmac.new(settings['vnpaySecret'].encode(),encoded.encode(),hashlib.sha512).hexdigest()
    page=buyer.get('/Orders/PaymentReturn?'+urllib.parse.urlencode(values))
    check(vnp_order['code'] in page and 'VNPAY' in page and buyer_api.get(f'/api/orders/{vnp_order["id"]}')['order']['paymentStatus']==before and before!='Paid','VNPAY return fixture displays order/method/current status and never treats verified as Paid; no gateway contacted')
    values.pop('vnp_SecureHash');values['vnp_TransactionNo']=str(uuid.uuid4().int%1000000000000000000+1);canonical=urllib.parse.urlencode(sorted(values.items()));values['vnp_SecureHash']=hmac.new(settings['vnpaySecret'].encode(),canonical.encode(),hashlib.sha512).hexdigest()
    assert api.get('/api/payments/vnpay/ipn?'+urllib.parse.urlencode(values))['RspCode']=='00'
    stock_reserved=api.get(f'/api/books/{book}')['stockQuantity'];buyer.post(f'/Orders/Details/{vnp_order["id"]}?handler=Cancel',{'reason':'Frontend paid order cancellation'},buyer.get(f'/Orders/Details/{vnp_order["id"]}'))
    request=next(x for x in api.get('/api/admin/cancellation-requests') if x['orderId']==vnp_order['id']);admin.post('/Admin/Orders?handler=Cancel',{'requestId':request['id'],'accept':'true','reason':'Frontend approval'},admin.get('/Admin/Orders'))
    refund=next(x for x in api.get('/api/admin/refunds') if x['orderId']==vnp_order['id']);admin.post('/Admin/Orders?handler=Refund',{'refundId':refund['id'],'reference':'FRONTEND-FIXTURE','note':'Manual fixture refund resolution'},admin.get('/Admin/Orders'))
    check(buyer_api.get(f'/api/orders/{vnp_order["id"]}')['order']['paymentStatus']=='Refunded' and api.get(f'/api/books/{book}')['stockQuantity']==stock_reserved+1,'frontend cancellation approval restores stock and records refund resolution after a fixture payment; not a real bank refund')
    session_context=out/'session-evidence-context.json';session_context.write_text(json.dumps({'userId':user,'excludeSid':buyer_api.sid}),encoding='utf-8')
    def session_evidence():return json.loads(subprocess.check_output(['powershell','-NoProfile','-ExecutionPolicy','Bypass','-File','Tests/Read-FrontendSessionEvidence.ps1','-SettingsPath',str(Path(a.settings).resolve()),'-ContextPath',str(session_context.resolve())],text=True).strip())
    deadline=time.monotonic()+65
    while session_evidence()['frontendRotatedRefreshTokens']==0 and time.monotonic()<deadline:
        buyer.get('/Account/Profile');time.sleep(2)
    check(session_evidence()['frontendRotatedRefreshTokens']>0 and buyer_email in buyer.get('/Account/Profile'),'short-lived access tokens rotate refresh through the frontend while preserving the logged-in session')
    buyer.post('/Account/Logout',{},buyer.get('/Account/Profile'));check(session_evidence()['frontendActiveSessions']==0,'frontend logout revokes the Backend session instead of only clearing a browser cookie')
finally:
    (out/'frontend-results.json').write_text(json.dumps({'database':settings['database'],'checks_passed':len(checks),'checks':checks,'real_vnpay_gateway_called':False,'ai_started':False},ensure_ascii=False,indent=2),encoding='utf-8')
print('FRONTEND CHECKS PASSED:',len(checks))

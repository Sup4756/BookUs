"""Regression for N01-N06. Only an isolated database created by Run-ApiSmoke.ps1 is allowed."""
import argparse,datetime,html,http.cookiejar,json,re,ssl,subprocess,urllib.error,urllib.parse,urllib.request,uuid
from pathlib import Path
p=argparse.ArgumentParser();p.add_argument('--settings',required=True);p.add_argument('--output',required=True);args=p.parse_args()
settings=json.loads(Path(args.settings).read_text(encoding='utf-8-sig'));out=Path(args.output);results=[]
assert re.fullmatch(r'BookUs_ApiSmoke_[A-Za-z0-9_]+',settings['database'])
class Client:
    def __init__(self,base='https://localhost:7286'):
        self.base=base;self.token=None;self.url=None
        self.opener=urllib.request.build_opener(urllib.request.HTTPSHandler(context=ssl.create_default_context()),urllib.request.HTTPCookieProcessor(http.cookiejar.CookieJar()))
    def request(self,method,path,data=None,status=200,form=False,raw=None,content_type=None):
        headers={'Content-Type':content_type or ('application/x-www-form-urlencoded' if form else 'application/json')}
        if self.token:headers['Authorization']='Bearer '+self.token
        raw=raw if raw is not None else (None if data is None else (urllib.parse.urlencode(data).encode() if form else json.dumps(data).encode()))
        try:
            with self.opener.open(urllib.request.Request(self.base+path,data=raw,headers=headers,method=method),timeout=35) as r:code=r.status;body=r.read();self.url=r.geturl();self.headers=dict(r.headers)
        except urllib.error.HTTPError as e:code=e.code;body=e.read();self.url=e.geturl();self.headers=dict(e.headers)
        assert code==status,f'{method} {path.split("?")[0]} expected {status}, got {code}; now={datetime.datetime.now(datetime.timezone.utc).isoformat()}; issuedExpiry={getattr(self,"expiry",None)}'
        try:return json.loads(body) if body else None
        except (json.JSONDecodeError,UnicodeDecodeError):return body.decode(errors='replace')
    def get(self,path,status=200):return self.request('GET',path,status=status)
    def login(self,email):
        response=self.request('POST','/api/auth/login',{'email':email,'password':settings['password']});self.token=response['accessToken'];self.expiry=response['expiresAt']
    def acknowledge(self):self.request('POST','/api/cart/acknowledge',{'reviewToken':self.get('/api/cart')['reviewToken']},204)
def check(value,name):
    assert value,name
    results.append(name);print('PASS '+name,flush=True)
def register(prefix):
    c=Client();email=prefix+'-'+uuid.uuid4().hex[:8]+'@remediation.test'
    user=c.request('POST','/api/auth/register',{'email':email,'password':settings['password'],'confirmPassword':settings['password']},201)
    c.login(email);return c,user['id'],email
def token(body,name='__RequestVerificationToken'):
    match=re.search(r'name="'+re.escape(name)+r'"[^>]*value="([^"]+)"',body);assert match,name
    return html.unescape(match[1])
def cookie(email):
    c=Client('https://localhost:7386');page=c.get('/Account/Login')
    c.request('POST','/Account/Login',{'Input.Email':email,'Input.Password':settings['password'],'__RequestVerificationToken':token(page)},form=True)
    return c
def digest():
    value=subprocess.check_output(['powershell','-NoProfile','-ExecutionPolicy','Bypass','-File','Tests/Read-SmokeDatabaseFingerprint.ps1','-SettingsPath',str(Path(args.settings).resolve())],text=True).strip()
    assert re.fullmatch('[A-F0-9]{64}',value);return value

admin=Client();admin.login(settings['email']);public=Client()
supervisor,sid,supervisor_email=register('supervisor');all_permissions=admin.get('/api/admin/permissions')
role=admin.request('POST','/api/admin/roles',{'name':'Remediation_'+uuid.uuid4().hex[:8],'permissions':all_permissions,'reason':'N01 regression custom role'})
admin.request('PUT',f'/api/admin/users/{sid}/roles',{'roles':['Customer',role['name']],'reason':'custom supervisor'},204);supervisor.login(supervisor_email)
supervisor_cookie=cookie(supervisor_email)
book_input={'title':'N01 protected book','originalPrice':120000,'salePrice':100000,'stockQuantity':20}
book=supervisor.request('POST','/api/admin/books',book_input)['id']
old_cookie=cookie(settings['email']);csrf=token(old_cookie.get('/Admin/Books'))
system=next(r for r in supervisor.get('/api/admin/roles') if r['name']=='Admin');original=system['permissions']
try:
    supervisor.request('PUT','/api/admin/roles/'+system['id'],{**system,'permissions':[x for x in original if x not in ['Catalog.Manage','Role.Manage']],'reason':'revoke on existing sessions'})
    before=digest()
    for path,data in [(f'/api/admin/books/{book}',book_input),(f'/api/admin/books/{book}/visibility',{'isDeleted':True,'isForSale':False})]:admin.request('PUT',path,data,403)
    boundary='remediation'+uuid.uuid4().hex
    multipart=(f'--{boundary}\r\nContent-Disposition: form-data; name="file"; filename="test.png"\r\nContent-Type: image/png\r\n\r\n'.encode()+b'\x89PNG\r\n\x1a\n'+b'0'*16+f'\r\n--{boundary}--\r\n'.encode())
    admin.request('POST',f'/api/admin/books/{book}/cover',status=403,raw=multipart,content_type='multipart/form-data; boundary='+boundary)
    for handler in ['SoftDelete','Restore','DeletePermanent']:
        old_cookie.request('POST','/Admin/Books?handler='+handler,{'id':book,'__RequestVerificationToken':csrf},403,True)
    old_cookie.request('POST',f'/Admin/Books/Edit/{book}',{'Input.Title':'unauthorized','Input.OriginalPrice':120000,'Input.SalePrice':100000,'__RequestVerificationToken':csrf},403,True)
    old_cookie.request('POST','/Admin/Books/Create',{'Input.Title':'unauthorized','__RequestVerificationToken':csrf},403,True)
    check(digest()==before,'N01 old JWT/cookie cannot edit/hide/restore/delete/upload; entire test DB unchanged')
    fresh_cookie=cookie(settings['email']);fresh_csrf=token(fresh_cookie.get('/Admin/Books'))
    fresh_cookie.request('POST','/Admin/Books?handler=SoftDelete',{'id':book,'__RequestVerificationToken':fresh_csrf},403,True)
    fresh_api=Client();fresh_api.login(settings['email']);fresh_api.request('PUT',f'/api/admin/books/{book}/visibility',{'isDeleted':True,'isForSale':False},403)
    check(public.get(f'/api/books/{book}')['title']==book_input['title'] and 'Catalog.Manage' not in fresh_api.get('/api/auth/me')['permissions'],'N01 login again with cookie/JWT does not restore revoked catalog permission')
    system=supervisor.get('/api/admin/roles/'+system['id'])
    supervisor.request('PUT','/api/admin/roles/'+system['id'],{**system,'permissions':[],'reason':'check read surfaces after revocation'})
    before=digest()
    for path in [f'/api/admin/books/{book}',f'/api/admin/books/{book}/inventory','/api/admin/users','/api/admin/orders','/api/admin/payments','/api/admin/refunds','/api/moderation/reports']:
        admin.get(path,403)
    for path in ['/Admin/Books','/Admin/Categories','/Admin/Partners','/Admin/Accounts','/Admin/Orders','/Moderation/Queue','/Admin/DiscountCodes']:
        old_cookie.get(path,403)
    check(digest()==before,'N01 revoked read permissions deny all backoffice/API areas without DB writes')
    custom=supervisor.get('/api/admin/roles/'+role['id'])
    supervisor.request('PUT','/api/admin/roles/'+role['id'],{**custom,'permissions':[],'reason':'must preserve last manager'},400)
    check('Role.Manage' in supervisor.get('/api/auth/me')['permissions'],'N01 final available permission administrator still protected')
    for path in ['/Admin/Books','/Admin/Categories','/Admin/Partners','/Admin/Accounts','/Admin/Orders','/Moderation/Queue']:
        supervisor_cookie.get(path)
    edit=supervisor_cookie.get(f'/Admin/Books/Edit/{book}')
    supervisor_cookie.request('POST',f'/Admin/Books/Edit/{book}',{'Input.Title':'custom role edited','Input.OriginalPrice':120000,'Input.SalePrice':100000,'Input.IsForSale':'true','__RequestVerificationToken':token(edit)},form=True)
    check(public.get(f'/api/books/{book}')['title']=='custom role edited','N01 custom role edits through Razor without Admin/Staff/Moderator name')
finally:
    system=supervisor.get('/api/admin/roles/'+system['id'])
    supervisor.request('PUT','/api/admin/roles/'+system['id'],{**system,'permissions':original,'reason':'restore fixture role permissions'})

try:
    limited,lid,limited_email=register('limited');limited_role=supervisor.request('POST','/api/admin/roles',{'name':'Limited_'+uuid.uuid4().hex[:8],'permissions':['Order.Read'],'reason':'split read scopes'})
    supervisor.request('PUT',f'/api/admin/users/{lid}/roles',{'roles':['Customer',limited_role['name']],'reason':'limited custom role'},204);limited.login(limited_email)
    limited_web=cookie(limited_email);order_page=limited_web.get('/Admin/Orders');limited.get('/api/admin/orders');limited.get('/api/admin/payments',403)
    refs=[x['merchantReference'] for x in supervisor.get('/api/admin/payments')['items']]
    check(refs and not any(r in order_page for r in refs) and 'handler=Move' not in order_page and 'handler=Refund' not in order_page,'N01 Order.Read alone cannot read payment ledger or see mutation forms in the shared Razor page')
    latest=supervisor.get('/api/admin/roles/'+limited_role['id']);supervisor.request('PUT','/api/admin/roles/'+latest['id'],{**latest,'permissions':['Inventory.Adjust'],'reason':'live inventory scope'})
    edit=limited_web.get(f'/Admin/Books/Edit/{book}');limited_web.request('POST',f'/Admin/Books/Edit/{book}?handler=Adjust',{'delta':1,'reason':'custom inventory','__RequestVerificationToken':token(edit)},form=True)
    limited.request('PUT',f'/api/admin/books/{book}',book_input,403)
    check(limited.get(f'/api/admin/books/{book}')['stockQuantity']==21 and limited.get(f'/api/admin/books/{book}/inventory'),'N01 custom Inventory.Adjust works in both hosts without Catalog.Manage or relogin')
    latest=supervisor.get('/api/admin/roles/'+limited_role['id']);supervisor.request('PUT','/api/admin/roles/'+latest['id'],{**latest,'permissions':['Account.Manage'],'reason':'live account scope'})
    target,tid,_=register('lock-target');account_page=limited_web.get('/Admin/Accounts')
    limited_web.request('POST','/Admin/Accounts',{'id':tid,'roles':'Admin','locked':'true','reason':'account permission without role permission','__RequestVerificationToken':token(account_page)},form=True)
    target_data=supervisor.get('/api/admin/users/'+tid);target.get('/api/auth/me',401)
    check(target_data['user']['isLocked'] and [r['name'] for r in target_data['roles']]==['Customer'],'N01 Account.Manage can lock through Razor but cannot smuggle a role assignment')
    buyer,bid,buyer_email=register('buyer');guest=Client()
    isbn='978'+str(uuid.uuid4().int%1000000000).zfill(9);isbn+=str((-sum(int(n)*(1 if i%2==0 else 3) for i,n in enumerate(isbn)))%10)
    author_name='Remediation Author '+uuid.uuid4().hex[:8]
    supervisor.request('POST','/api/admin/partners/authors',{'name':author_name},204)
    author=next(a for a in public.get('/api/authors') if a['fullName']==author_name)
    category=public.get('/api/categories')[0]['id'];publisher=public.get('/api/publishers')[0]['id']
    data={'title':'N02 reviewed book','isbn':isbn,'originalPrice':120000,'salePrice':100000,'stockQuantity':20,'selectedAuthorIds':[author['id']],'selectedCategoryIds':[category],'publisherId':publisher}
    book=supervisor.request('POST','/api/admin/books',data)['id']
    guest.request('PUT','/api/cart/items',{'bookId':book,'quantity':1},204);old_review=guest.get('/api/cart')['reviewToken']
    data['salePrice']=90000;supervisor.request('PUT',f'/api/admin/books/{book}',data,204)
    guest.request('PUT','/api/cart/items',{'bookId':book,'quantity':2},204);cart=guest.get('/api/cart')
    check(cart['needsAcknowledgement'] and cart['items'][0]['priceChanged'],'N02 price warning survives quantity edits in guest cart')
    problem=guest.request('POST','/api/cart/acknowledge',{'reviewToken':old_review},409)
    check(problem['code']=='cart_review_stale','N02 acknowledge rejects an old viewed snapshot')
    guest.acknowledge();supervisor.request('POST',f'/api/admin/books/{book}/inventory',{'delta':-1,'reason':'stock changed after acknowledge'},204)
    buyer.request('PUT','/api/cart/items',{'bookId':book,'quantity':1},204)
    guest.login(buyer_email);cart=guest.get('/api/cart')
    check(cart['items'][0]['quantity']==3 and cart['needsAcknowledgement'] and cart['items'][0]['observationMissing'],'N02 merge preserves quantity and unresolved guest/customer observation differences')
    guest.request('PUT','/api/cart/items',{'bookId':book,'quantity':3},204)
    problem=guest.request('POST','/api/checkout/quote',{},409)
    check(problem['items'][0]['bookId']==book,'N02 shared quote denies unreviewed merged cart with actionable line details')
    guest.acknowledge();web=cookie(buyer_email);checkout=web.get('/Checkout');old_ticket=token(checkout,'Input.Ticket');checkout_csrf=token(checkout)
    data['salePrice']=85000;supervisor.request('PUT',f'/api/admin/books/{book}',data,204)
    guest.request('PUT','/api/cart/items',{'bookId':book,'quantity':2},204)
    problem=guest.request('POST','/api/checkout/quote',{},409)
    check(problem['items'][0]['currentUnitPrice']==85000 and 'price_changed' in problem['items'][0]['reasons'],'N02 server identifies the changed book/current price and blocks direct quote')
    cart_page=web.get('/Cart');cart_csrf=token(cart_page)
    web.request('POST','/Cart',{'bookId':book,'quantity':2,'__RequestVerificationToken':cart_csrf},form=True)
    web.get('/Checkout');check(urllib.parse.urlsplit(web.url).path=='/Cart','N02 Razor GET checkout cannot bypass review')
    web.request('POST','/Checkout',{'Input.ReceiverName':'Test','Input.ReceiverPhone':'0900000000','Input.Address':'Isolated','Input.Method':'COD','Input.Ticket':old_ticket,'__RequestVerificationToken':checkout_csrf},form=True)
    check(urllib.parse.urlsplit(web.url).path=='/Cart','N02 Razor direct POST with a previously issued ticket cannot bypass review')
    stale=guest.get('/api/cart')['reviewToken'];data['salePrice']=80000;supervisor.request('PUT',f'/api/admin/books/{book}',data,204)
    guest.request('POST','/api/cart/acknowledge',{'reviewToken':stale},409)
    guest.acknowledge();q=guest.request('POST','/api/checkout/quote',{})
    supervisor.request('POST',f'/api/admin/books/{book}/inventory',{'delta':-1,'reason':'changed after quote'},204)
    payload={'receiverName':'Reviewed buyer','receiverPhone':'0900000000','address':'Isolated','method':'COD','ticket':q['ticket'],'total':1}
    before_count=guest.get('/api/orders')['total'];guest.request('POST','/api/orders',payload,409)
    guest.acknowledge();problem=guest.request('POST','/api/orders',payload,409)
    check(problem['code']=='checkout_changed' and guest.get('/api/orders')['total']==before_count and public.get(f'/api/books/{book}')['stockQuantity']==18,'N02 stock changes after ticket still invalidate that ticket after re-acknowledge; no partial order or stock loss')
    payload['ticket']=guest.request('POST','/api/checkout/quote',{})['ticket'];order=guest.request('POST','/api/orders',payload);retry=guest.request('POST','/api/orders',payload)
    check(order['id']==retry['id'] and order['totalAmount']==185000 and public.get(f'/api/books/{book}')['stockQuantity']==16,'N02 fresh acknowledged quote creates one COD order with server total and one stock decrement')
    # A fresh cookie uses the same stored observation rules, even though protection purposes differ by host.
    web_page=web.get('/Cart');check('role="alert"' not in web_page,'N02 acknowledged cart is cleared after the completed checkout submission')

    good=supervisor.request('POST','/api/admin/books',{'title':'Atomic good '+uuid.uuid4().hex[:6],'originalPrice':20000,'salePrice':10000,'stockQuantity':5})['id']
    bad_title='Atomic unavailable '+uuid.uuid4().hex[:6]
    bad=supervisor.request('POST','/api/admin/books',{'title':bad_title,'originalPrice':20000,'salePrice':10000,'stockQuantity':5})['id']
    for item in [good,bad]:guest.request('PUT','/api/cart/items',{'bookId':item,'quantity':1},204)
    atomic_quote=guest.request('POST','/api/checkout/quote',{});before_count=guest.get('/api/orders')['total']
    supervisor.request('POST',f'/api/admin/books/{bad}/inventory',{'delta':-5,'reason':'became unavailable after quote'},204)
    problem=guest.request('POST','/api/orders',{**payload,'ticket':atomic_quote['ticket']},409)
    affected=next(x for x in problem['items'] if x['bookId']==bad)
    check(affected['currentStock']==0 and 'insufficient_stock' in affected['reasons'] and guest.get('/api/orders')['total']==before_count and public.get(f'/api/books/{good}')['stockQuantity']==5,'N04 II.5.6 identifies the unavailable book and rolls back the whole multi-line checkout')
    web_page=web.get('/Cart')
    check(bad_title in web_page and 'field-validation-error' in web_page,'N04 fallback cart shows the actual unavailable title and line error')

    filtered=public.get('/api/books?'+urllib.parse.urlencode({'q':author_name,'categoryId':category,'publisherId':publisher,'minPrice':80000,'maxPrice':80000,'inStock':'true','page':1,'pageSize':1}))
    exact=public.get('/api/books?q='+isbn)
    check(filtered['total']==1 and filtered['items'][0]['id']==book and exact['items'][0]['id']==book,'N03 search by author/ISBN with combined category/publisher/price/stock filters')
    for index in range(12):supervisor.request('POST','/api/admin/books',{**data,'title':'Filtered page '+str(index),'isbn':None,'stockQuantity':2})
    filters={'q':author_name,'categoryId':category,'minPrice':80000,'maxPrice':80000}
    page=web.get('/Books?'+urllib.parse.urlencode(filters));next_links=[]
    for href in re.findall(r'href="([^"]+)"',page):
        values={k.lower():v for k,v in urllib.parse.parse_qs(urllib.parse.urlsplit(html.unescape(href)).query).items()}
        if values.get('pageindex')==['2'] and values.get('q')==[author_name] and values.get('categoryid')==[str(category)] and values.get('minprice')==['80000'] and values.get('maxprice')==['80000']:next_links.append(html.unescape(href))
    assert next_links;web.get(next_links[0]);empty=web.get('/Books?q='+uuid.uuid4().hex)
    check('empty-state__title' in empty,'N03 actual Razor pagination preserves keyword/category/price filters and renders no-results message')
    for path,client in [('/api/books',public),('/api/admin/books',supervisor),('/api/orders',guest),('/api/admin/orders',supervisor),('/api/admin/payments',supervisor),('/api/admin/users',supervisor),('/api/admin/account-audit',supervisor),('/api/admin/security-audit',supervisor),(f'/api/books/{book}/reviews',public)]:
        for page in [0,-1,2147483647]:
            problem=client.get(path+'?page='+str(page),400)
            assert problem['code']=='invalid_pagination' and problem['status']==400
    check(True,'N03 every paged API rejects zero/negative/overflow offsets with400, never500')
    for size in [0,-1,101]:public.get('/api/books?pageSize='+str(size),400)
    check(True,'N03 pageSize boundaries are validated')
    problem=public.get('/api/unknown-remediation-route',404)
    check(problem['code']=='not_found' and problem['traceId'] and public.headers['Content-Type'].startswith('application/problem+json'),'N04 unknown routes produce standard ProblemDetails rather than empty404')
    problem=supervisor.request('POST',f'/api/admin/orders/{order["id"]}/status',{'version':-1,'next':'Preparing','confirmCod':False},409)
    check(problem['code']=='stale_version','N04 stale order is409/stale_version')
    report=supervisor.get('/api/moderation/reports')[0]
    problem=supervisor.request('POST',f'/api/moderation/reports/{report["id"]}/decision',{'version':-1,'action':'close','reason':'stale regression'},409)
    check(problem['code']=='stale_version','N04 stale moderation is409/stale_version')
    current=supervisor.get('/api/admin/roles/'+role['id']);supervisor.request('PUT','/api/admin/roles/'+role['id'],{**current,'reason':'version refresh'})
    problem=supervisor.request('PUT','/api/admin/roles/'+role['id'],{**current,'reason':'stale regression'},409)
    check(problem['code']=='stale_version','N04 stale role is409/stale_version')
    validation=public.request('POST','/api/auth/register',{},400)
    check(validation['code']=='validation_failed' and validation['errors'] and validation['traceId'],'N04 model validation uses the same problem envelope plus field errors')
    insecure=Client('http://localhost:5286');problem=insecure.get('/health',400)
    check(problem['code']=='https_required' and problem['status']==400,'N04 HTTP rejection uses the same envelope without sending credentials over HTTP')
    # Contract validation: verify declared body fields/types for actual responses without a new testing dependency.
    doc=public.get('/openapi/v1.json');(out/'openapi.json').write_text(json.dumps(doc,ensure_ascii=False,indent=2),encoding='utf-8')
    def validate(value,schema):
        if '$ref' in schema:
            target=doc
            for component in schema['$ref'].removeprefix('#/').split('/'):target=target[component]
            return validate(value,target)
        if value is None:
            kind=schema.get('type');assert kind is None or kind=='null' or isinstance(kind,list) and 'null' in kind or schema.get('nullable'),schema
            return
        for part in schema.get('allOf',[]):validate(value,part)
        if isinstance(value,dict):
            assert set(schema.get('required',[]))<=set(value),(schema.get('required'),list(value))
            for key,sub in schema.get('properties',{}).items():
                if key in value:validate(value[key],sub)
        elif isinstance(value,list):
            for item in value:validate(item,schema.get('items',{}))
        else:
            kind=schema.get('type');kind=[kind] if isinstance(kind,str) else kind
            if kind:
                assert ('string' in kind and isinstance(value,str)) or ('integer' in kind and type(value)==int) or ('number' in kind and type(value) in [int,float]) or ('boolean' in kind and type(value)==bool),(kind,type(value).__name__)
    samples=[('/api/auth/me',guest),('/api/admin/roles',supervisor),('/api/admin/users',supervisor),('/api/books',public),(f'/api/books/{book}',public),('/api/cart',guest),('/api/orders',guest),(f'/api/orders/{order["id"]}',guest),('/api/admin/payments',supervisor),(f'/api/books/{book}/reviews',public),('/api/reports',guest),('/api/moderation/reports',supervisor),(f'/api/moderation/reports/{report["id"]}',supervisor)]
    for path,client in samples:
        operation=next(v['get'] for k,v in doc['paths'].items() if k==path or (re.fullmatch(re.sub(r'\{[^}]+\}',r'[^/]+',k),path) and 'get' in v))
        schema=operation['responses']['200']['content']['application/json']['schema'];assert schema
        validate(client.get(path),schema)
    check(True,'N06 principal response schemas describe real auth/catalog/cart/order/payment/review/report/moderation responses')
    scheme=doc['components']['securitySchemes']['Bearer']
    check(scheme['type']=='http' and scheme['scheme']=='bearer' and doc['paths']['/api/auth/me']['get']['security'] and not doc['paths']['/api/books']['get'].get('security') and not doc['paths']['/api/payments/vnpay/ipn']['get'].get('security'),'N06 bearer metadata marks protected operations while public/provider callbacks stay public')
finally:
    (out/'remediation-results.json').write_text(json.dumps({'database':settings['database'],'checks_passed':len(results),'checks':results,'real_vnpay_gateway_called':False},ensure_ascii=False,indent=2),encoding='utf-8')
print('REMEDIATION CHECKS PASSED:',len(results))

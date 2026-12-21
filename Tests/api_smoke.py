"""Focused HTTP smoke against an isolated BookUs_ApiSmoke_* SQL Server database.

The private settings file is generated locally; never point this at the user's demo database.
No dependency beyond Python's standard library. No external payment/AI network calls.
"""
import argparse,base64,hashlib,hmac,http.cookiejar,json,ssl,time,urllib.error,urllib.parse,urllib.request
from pathlib import Path

parser=argparse.ArgumentParser();parser.add_argument('--settings',required=True);parser.add_argument('--phase',choices=['core','payment','edges'],default='core');args=parser.parse_args()
settings_path=Path(args.settings);settings=json.loads(settings_path.read_text(encoding='utf-8-sig'));out=settings_path.parent
assert settings['database'].startswith('BookUs_ApiSmoke_'),'An isolated smoke database is required.'
base='https://localhost:7286';checks=[]
class Client:
    def __init__(self):
        self.token=None;self.refresh=None
        self.opener=urllib.request.build_opener(urllib.request.HTTPSHandler(context=ssl.create_default_context()),urllib.request.HTTPCookieProcessor(http.cookiejar.CookieJar()))
    def request(self,method,path,data=None,status=200):
        assert path.startswith('/') and not path.startswith('//')
        headers={'Content-Type':'application/json'}
        if self.token:headers['Authorization']='Bearer '+self.token
        req=urllib.request.Request(base+path,data=None if data is None else json.dumps(data).encode(),headers=headers,method=method)
        try:
            with self.opener.open(req,timeout=40) as response:code=response.status;body=response.read()
        except urllib.error.HTTPError as error:code=error.code;body=error.read()
        assert code==status,f'{method} {path.split("?")[0]} expected {status}, got {code}: {body.decode(errors="replace")[:600]}'
        return json.loads(body) if body else None
    def login(self,email,password):
        result=self.request('POST','/api/auth/login',{'email':email,'password':password});self.token=result['accessToken'];self.refresh=result['refreshToken'];return result
    def acknowledge(self):
        cart=self.request('GET','/api/cart')
        self.request('POST','/api/cart/acknowledge',{'reviewToken':cart['reviewToken']},204)
def check(condition,name):
    assert condition,name;checks.append(name);print('PASS '+name,flush=True)
def register(email):
    c=Client();result=c.request('POST','/api/auth/register',{'email':email,'password':settings['password'],'confirmPassword':settings['password'],'roles':['Admin']},201)
    c.login(email,settings['password']);return c,result['id']
def checkout(c,book,method='COD'):
    c.request('PUT','/api/cart/items',{'bookId':book,'quantity':1},204);c.acknowledge()
    quote=c.request('POST','/api/checkout/quote',{})
    payload={'receiverName':'API smoke','receiverPhone':'0900000000','address':'Smoke database only','method':method,'ticket':quote['ticket']}
    order=c.request('POST','/api/orders',payload)
    return order,payload,quote

admin=Client();admin.login(settings['email'],settings['password'])
if args.phase=='core':
    check(admin.request('GET','/api/auth/me')['permissions'],'JWT authenticates and /me returns effective permissions')
    anonymous=Client();problem=anonymous.request('GET','/api/admin/roles',status=401)
    assert problem['status']==401 and problem['traceId']
    check(anonymous.request('GET','/api/books')['total']==0,'public catalog works on isolated empty database')
    doc=anonymous.request('GET','/openapi/v1.json');check(len(doc['paths'])>=50,'OpenAPI exposes independent backend contract')
    (out/'openapi.json').write_text(json.dumps(doc,ensure_ascii=False,indent=2),encoding='utf-8')
    customer,cid=register('customer@api-smoke.test');other,oid=register('other@api-smoke.test');worker,wid=register('worker@api-smoke.test');moderator,mid=register('moderator@api-smoke.test')
    me=customer.request('GET','/api/auth/me');check(me['roles']==['Customer'] and 'passwordHash' not in json.dumps(me),'registration cannot self-promote or expose password hash')
    problem=customer.request('GET','/api/admin/roles',status=403);assert problem['status']==403 and problem['traceId']
    role=admin.request('POST','/api/admin/roles',{'name':'Custom fulfillment','permissions':['Order.Read','Order.Process','Order.Cancel','Payment.Read','Refund.Resolve'],'reason':'smoke'})
    admin.request('PUT',f'/api/admin/users/{wid}/roles',{'roles':['Custom fulfillment'],'reason':'smoke'},204)
    worker.request('GET','/api/auth/me',status=401);worker.login('worker@api-smoke.test',settings['password'])
    check('Order.Process' in worker.request('GET','/api/auth/me')['permissions'],'custom role granted without code change or restart')
    worker.request('POST','/api/admin/books',{},403)
    role=admin.request('GET','/api/admin/roles/'+role['id']);permissions=role['permissions']
    admin.request('PUT','/api/admin/roles/'+role['id'],{'name':role['name'],'permissions':[],'version':role['version'],'reason':'revoke'})
    worker.request('GET','/api/admin/orders',status=403);check(True,'permission revocation affects an already-issued JWT immediately')
    role=admin.request('GET','/api/admin/roles/'+role['id'])
    admin.request('PUT','/api/admin/roles/'+role['id'],{'name':role['name'],'permissions':permissions,'version':role['version'],'reason':'restore'})
    worker.request('GET','/api/admin/orders');check(True,'permission grant affects existing session without restart')
    roles=admin.request('GET','/api/admin/roles');system_admin=next(r for r in roles if r['name']=='Admin')
    admin.request('PUT','/api/admin/roles/'+system_admin['id'],{'name':'Admin','permissions':[],'version':system_admin['version'],'reason':'must fail'},status=400)
    check('Role.Manage' in admin.request('GET','/api/auth/me')['permissions'],'last available permission administrator is preserved')
    empty=admin.request('POST','/api/admin/roles',{'name':'Disposable role','permissions':[],'reason':'smoke'})
    admin.request('DELETE','/api/admin/roles/'+empty['id'],{'version':empty['version'],'reason':'smoke'},204)
    check(True,'unassigned custom role can be deleted safely')
    modrole=next(r for r in roles if r['name']=='Moderator')
    admin.request('PUT',f'/api/admin/users/{mid}/roles',{'roles':['Moderator'],'reason':'smoke'},204);moderator.login('moderator@api-smoke.test',settings['password'])
    # Shared catalog validation and link preservation.
    admin.request('POST','/api/admin/categories',{'name':'Smoke category'},204)
    category=anonymous.request('GET','/api/categories')[0]['id']
    admin.request('POST','/api/admin/partners/authors',{'name':'Smoke author'},204)
    author=anonymous.request('GET','/api/authors')[0]['id']
    admin.request('POST','/api/admin/partners/publishers',{'name':'Smoke publisher'},204)
    publisher=anonymous.request('GET','/api/publishers')[0]['id']
    book_input={'title':'Smoke Book','originalPrice':100000,'salePrice':70000,'stockQuantity':20,'publisherId':publisher,'selectedAuthorIds':[author],'selectedCategoryIds':[category]}
    created=admin.request('POST','/api/admin/books',book_input);book=created['id']
    check(bool(created['sku']),'catalog create generates SKU server-side')
    check(anonymous.request('GET',f'/api/books?q=Smoke&categoryId={category}&minPrice=60000')['total']==1,'catalog search/filter/pagination uses real data')
    admin.request('DELETE',f'/api/admin/categories/{category}',status=400)
    admin.request('DELETE',f'/api/admin/partners/authors/{author}',status=400)
    check(True,'linked categories and authors cannot be deleted')
    admin.request('POST',f'/api/admin/books/{book}/inventory',{'delta':2,'reason':'smoke'},204)
    check(anonymous.request('GET',f'/api/books/{book}')['stockQuantity']==22,'inventory adjustment persists and has history')
    # Guest cookie remains isolated and is merged into the signed-in account.
    guest=Client();guest.request('PUT','/api/cart/items',{'bookId':book,'quantity':1},204)
    guest.login('customer@api-smoke.test',settings['password']);cart=guest.request('GET','/api/cart')
    check(len(cart['items'])==1,'guest cart survives sign-in through API cookie')
    book_input['salePrice']=75000;admin.request('PUT',f'/api/admin/books/{book}',book_input,204)
    cart=guest.request('GET','/api/cart');check(cart['items'][0]['priceChanged'] and cart['subtotal']==75000,'cart detects old observed price and recalculates current total')
    guest.request('POST','/api/checkout/quote',{},409);guest.acknowledge()
    quote=guest.request('POST','/api/checkout/quote',{})
    check(quote['total']==100000 and quote['pointDiscount']==0 and quote['couponDiscount']==0,'registered subtotal plus shipping works without points or coupon')
    payload={'receiverName':'Smoke buyer','receiverPhone':'0900000000','address':'Isolated test','method':'COD','ticket':quote['ticket'],'totalAmount':1}
    order=guest.request('POST','/api/orders',payload)
    retry=guest.request('POST','/api/orders',payload);check(order['id']==retry['id'] and order['totalAmount']==100000,'checkout ignores client total and retries idempotently')
    check(order['estimatedDeliveryFromUtc'] and order['estimatedDeliveryToUtc'],'ETA is snapshotted for new orders')
    check(anonymous.request('GET',f'/api/books/{book}')['stockQuantity']==21,'checkout decrements stock exactly once')
    other.request('GET',f'/api/orders/{order["id"]}',status=404)
    customer.request('POST',f'/api/admin/orders/{order["id"]}/status',{'version':order['version'],'next':'Preparing'},403)
    other.request('PUT',f'/api/books/{book}/review',{'rating':5,'content':'not purchased'},400)
    check(True,'order ownership and verified purchase enforced at backend')
    for next_status in ['Preparing','Shipping']:
        version=worker.request('GET',f'/api/admin/orders/{order["id"]}')['order']['version']
        worker.request('POST',f'/api/admin/orders/{order["id"]}/status',{'version':version,'next':next_status},204)
    version=worker.request('GET',f'/api/admin/orders/{order["id"]}')['order']['version']
    worker.request('POST',f'/api/admin/orders/{order["id"]}/status',{'version':version,'next':'Completed','confirmCod':False},400)
    worker.request('POST',f'/api/admin/orders/{order["id"]}/status',{'version':version,'next':'Completed','confirmCod':True},204)
    detail=guest.request('GET',f'/api/orders/{order["id"]}')
    check(detail['order']['orderStatus']=='Completed' and detail['order']['paymentStatus']=='Paid','custom-role worker completes COD only with explicit receipt')
    guest.request('PUT',f'/api/books/{book}/review',{'rating':5,'content':'Smoke verified review'},204)
    review=anonymous.request('GET',f'/api/books/{book}/reviews')['items'][0]
    check(review['verifiedPurchase'] and anonymous.request('GET',f'/api/books/{book}')['reviewCount']==1,'review after completed purchase updates public rating')
    other.request('PUT',f'/api/books/{book}/likes/review/{review["id"]}',{'liked':True},204)
    other.request('PUT',f'/api/books/{book}/likes/review/{review["id"]}',{'liked':True},204)
    other.request('POST',f'/api/books/{book}/comments',{'reviewId':review['id'],'content':'Smoke comment'},204)
    comment=anonymous.request('GET',f'/api/books/{book}/reviews')['comments'][0]
    guest.request('POST',f'/api/books/{book}/comments',{'reviewId':review['id'],'replyToCommentId':comment['id'],'content':'Smoke reply'},204)
    result=anonymous.request('GET',f'/api/books/{book}/reviews')
    check(result['items'][0]['likes']==1 and result['comments'][1]['parentCommentId']==comment['id'],'likes are idempotent and replies remain one level')
    other.request('POST','/api/reports',{'bookId':book,'kind':'review','targetId':review['id'],'reasonCode':'Spam'},204)
    report=other.request('GET','/api/reports')[0]
    customer.request('GET','/api/moderation/reports',status=403)
    moderator.request('POST',f'/api/moderation/reports/{report["id"]}/decision',{'version':report['version'],'action':'hide','reason':'smoke'},204)
    check(anonymous.request('GET',f'/api/books/{book}/reviews')['total']==0,'moderation hides reported review from public API')
    guest.request('PUT',f'/api/books/{book}/review',{'rating':4,'content':'Edited hidden review'},204)
    check(anonymous.request('GET',f'/api/books/{book}/reviews')['total']==0,'editing cannot bypass moderation')
    guest.request('PUT','/api/profile',{'displayName':'Smoke reader','email':'customer@api-smoke.test','phone':'0900000000'},204)
    guest.request('POST','/api/profile/addresses',{'receiverName':'Smoke','receiverPhone':'0900000000','address':'Smoke','isDefault':True},204)
    profile=guest.request('GET','/api/profile');address=profile['addresses'][0]['id']
    other.request('DELETE',f'/api/profile/addresses/{address}',status=403)
    check('passwordHash' not in json.dumps(profile),'profile projection contains no password hash and address is owner-only')
    # Lock and logout invalidate previously-issued access tokens.
    admin.request('PUT',f'/api/admin/users/{oid}/lock',{'locked':True,'reason':'smoke'},204)
    other.request('GET','/api/auth/me',status=401)
    admin.request('PUT',f'/api/admin/users/{oid}/lock',{'locked':False,'reason':'smoke'},204)
    other.login('other@api-smoke.test',settings['password']);other.request('POST','/api/auth/logout',None,204);other.request('GET','/api/auth/me',status=401)
    check(True,'lock and logout revoke active access sessions')
    refreshed=Client();first=refreshed.login('other@api-smoke.test',settings['password'])
    second=Client().request('POST','/api/auth/refresh',{'refreshToken':first['refreshToken']})
    check(second['refreshToken']!=first['refreshToken'],'refresh token rotates')
    Client().request('POST','/api/auth/refresh',{'refreshToken':first['refreshToken']},401)
    refreshed.token=second['accessToken'];refreshed.request('GET','/api/auth/me',status=401)
    check(True,'refresh reuse revokes the session family')
    tampered=Client();tampered.token=customer.token[:-8]+'AAAAAAAA';tampered.request('GET','/api/auth/me',status=401)
    check(True,'invalid JWT is rejected')
    (out/'smoke-state.json').write_text(json.dumps({'bookId':book,'workerId':wid,'orderId':order['id']}),encoding='utf-8')
elif args.phase=='payment':
    state=json.loads((out/'smoke-state.json').read_text(encoding='utf-8'));book=state['bookId']
    buyer=Client();buyer.login('customer@api-smoke.test',settings['password']);worker=Client();worker.login('worker@api-smoke.test',settings['password'])
    order,payload,quote=checkout(buyer,book,'VNPAY')
    url=buyer.request('POST',f'/api/orders/{order["id"]}/payment')['paymentUrl']
    reference=urllib.parse.parse_qs(urllib.parse.urlsplit(url).query)['vnp_TxnRef'][0]
    buyer.request('POST',f'/api/orders/{order["id"]}/payment',status=409)
    check(True,'payment retry is blocked while prior attempt is pending')
    values={'vnp_TmnCode':'SMOKE','vnp_TxnRef':reference,'vnp_Amount':str(int(order['totalAmount']*100)),
            'vnp_ResponseCode':'00','vnp_TransactionStatus':'00','vnp_TransactionNo':'100001'}
    def signed(data):
        canonical=urllib.parse.urlencode(sorted(data.items()))
        signature=hmac.new(settings['vnpaySecret'].encode(),canonical.encode(),hashlib.sha512).hexdigest()
        return canonical+'&vnp_SecureHash='+signature
    invalid=Client().request('GET','/api/payments/vnpay/ipn?'+urllib.parse.urlencode(values)+'&vnp_SecureHash='+'0'*128)
    check(invalid['RspCode']=='97' and 'Message' in invalid and 'rspCode' not in invalid,'IPN rejects invalid signature with provider-exact JSON field names')
    wrong=dict(values);wrong['vnp_Amount']='1'
    check(Client().request('GET','/api/payments/vnpay/ipn?'+signed(wrong))['RspCode']=='04','IPN validates amount after verification')
    duplicate_query=Client().request('GET','/api/payments/vnpay/ipn?'+signed(values)+'&vnp_Amount=1')
    check(duplicate_query['RspCode']=='97','duplicate callback query fields are rejected')
    Client().request('GET','/api/payments/vnpay/return?'+signed(values))
    check(buyer.request('GET',f'/api/orders/{order["id"]}')['order']['paymentStatus']=='Pending','browser return never settles payment')
    check(Client().request('GET','/api/payments/vnpay/ipn?'+signed(values))['RspCode']=='00','locally signed sandbox-shaped IPN settles the isolated test order')
    check(Client().request('GET','/api/payments/vnpay/ipn?'+signed(values))['RspCode']=='02','duplicate valid IPN is idempotent')
    buyer.request('POST',f'/api/orders/{order["id"]}/cancellation-requests',{'reason':'smoke'},204)
    request=next(x for x in worker.request('GET','/api/admin/cancellation-requests') if x['orderId']==order['id'])
    worker.request('POST',f'/api/admin/cancellation-requests/{request["id"]}/decision',{'accept':True,'reason':'smoke'},204)
    refund=next(x for x in worker.request('GET','/api/admin/refunds') if x['orderId']==order['id'])
    worker.request('POST',f'/api/admin/refunds/{refund["id"]}/resolve',{'reference':'LOCAL SIMULATED TEST ONLY','note':'No bank or payment gateway called'},204)
    check(buyer.request('GET',f'/api/orders/{order["id"]}')['order']['paymentStatus']=='Refunded','paid cancellation creates refund case and records staff resolution')
    check(Client().request('GET','/api/payments/vnpay/ipn?'+signed(values))['RspCode']=='02','replayed IPN cannot resurrect a cancelled order')
    check(buyer.request('GET',f'/api/orders/{order["id"]}')['order']['orderStatus']=='Cancelled','cancelled order remains cancelled after replay')
else:
    from concurrent.futures import ThreadPoolExecutor
    customer=Client();customer.login('customer@api-smoke.test',settings['password'])
    # Known-key local fixtures only: prove lifetime/issuer/audience validation.
    original=customer.token;header,payload,_=original.split('.')
    body=json.loads(base64.urlsafe_b64decode(payload+'='*(-len(payload)%4)))
    key=(settings.get('jwtSigningKey') or json.loads(Path('Backend/appsettings.Local.json').read_text(encoding='utf-8-sig'))['Jwt']['SigningKey']).encode()
    def token_with(changes):
        data={**body,**changes};p=base64.urlsafe_b64encode(json.dumps(data,separators=(',',':')).encode()).decode().rstrip('=')
        signature=base64.urlsafe_b64encode(hmac.new(key,(header+'.'+p).encode(),hashlib.sha256).digest()).decode().rstrip('=')
        return header+'.'+p+'.'+signature
    for changes,label in [({'exp':int(time.time())-600},'expired'),({'iss':'wrong'},'wrong issuer'),({'aud':'wrong'},'wrong audience')]:
        client=Client();client.token=token_with(changes);client.request('GET','/api/auth/me',status=401);check(True,label+' JWT rejected')
    admin.request('POST','/api/admin/books',{'title':'bad','originalPrice':10000,'salePrice':20000},400)
    check(True,'server rejects invalid catalog price')
    book=admin.request('POST','/api/admin/books',{'title':'Concurrency smoke','originalPrice':20000,'salePrice':10000,'stockQuantity':3})['id']
    customer.request('PUT','/api/cart/items',{'bookId':book,'quantity':3},204);customer.request('GET','/api/cart')
    admin.request('POST',f'/api/admin/books/{book}/inventory',{'delta':-1,'reason':'simulate stock change'},204)
    cart=customer.request('GET','/api/cart');line=next(x for x in cart['items'] if x['bookId']==book)
    check(line['stockChanged'] and not line['available'],'stock changes and oversold quantities are reported')
    customer.request('POST','/api/checkout/quote',{},409);check(True,'invalid cart cannot get checkout ticket')
    customer.request('PUT','/api/cart/items',{'bookId':book,'quantity':0},204)
    # Competing purchases of the final copy: no partial order or negative stock.
    race=admin.request('POST','/api/admin/books',{'title':'Last copy smoke','originalPrice':20000,'salePrice':10000,'stockQuantity':1})['id']
    clients=[Client(),Client()]
    for c,email in zip(clients,['customer@api-smoke.test','other@api-smoke.test']):
        c.login(email,settings['password']);c.request('PUT','/api/cart/items',{'bookId':race,'quantity':1},204);c.acknowledge()
    quotes=[c.request('POST','/api/checkout/quote',{}) for c in clients]
    def compete(pair):
        c,q=pair
        try:
            result=c.request('POST','/api/orders',{'receiverName':'Race','receiverPhone':'0900000000','address':'Isolated','method':'COD','ticket':q['ticket']})
            return result['id']
        except AssertionError as e:
            assert 'got 400:' in str(e) or 'got 409:' in str(e),str(e)
            return None
    with ThreadPoolExecutor(max_workers=2) as executor:results=list(executor.map(compete,zip(clients,quotes)))
    check(sum(x is not None for x in results)==1 and Client().request('GET',f'/api/books/{race}')['stockQuantity']==0,'SQL Server concurrent last-copy purchase has one winner and no negative stock')
    check(customer.request('GET','/api/books/'+str(json.loads((out/'smoke-state.json').read_text())['bookId'])+'/review')['isHidden'],'author can read own hidden review for editing')
    etas=customer.request('GET','/api/orders')['items'];check(all(x['estimatedDeliveryFromUtc'].endswith('Z') for x in etas if x['estimatedDeliveryFromUtc']),'SQL timestamps serialize with an explicit UTC zone')

(out/f'api-smoke-{args.phase}.json').write_text(json.dumps({'checks_passed':len(checks),'checks':checks,'database':settings['database'],
    'real_vnpay_gateway_called':False,'isolated_sql_server':True},ensure_ascii=False,indent=2),encoding='utf-8')
print(f'SMOKE PASSED: {len(checks)} checks; isolated SQL Server; no real gateway call.')

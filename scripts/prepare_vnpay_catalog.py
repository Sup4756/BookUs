"""Seed only a new Sandbox's accounts/catalog through local API; never create orders/payments."""
import argparse,json,ssl,urllib.request,urllib.error
from pathlib import Path

parser=argparse.ArgumentParser();parser.add_argument('--settings',required=True);args=parser.parse_args()
settings=json.loads(Path(args.settings).read_text(encoding='utf-8-sig'))
assert 'Database=BookUs_VnpaySandbox_' in settings['ConnectionStrings']['DefaultConnection']
base='https://localhost:7296';token=None
def request(method,path,data=None):
    assert path.startswith('/api/') and not any(term in path for term in ('checkout','orders','payments')),'Preparation cannot call commerce endpoints.'
    headers={'Content-Type':'application/json'}
    if token:headers['Authorization']='Bearer '+token
    req=urllib.request.Request(base+path,headers=headers,method=method,data=None if data is None else json.dumps(data).encode())
    with urllib.request.urlopen(req,context=ssl.create_default_context(),timeout=40) as response:
        body=response.read();return json.loads(body) if body else None

bootstrap=settings['Bootstrap'];token=request('POST','/api/auth/login',{'email':bootstrap['AdminEmail'],'password':bootstrap['AdminPassword']})['accessToken']
assert 'Catalog.Manage' in request('GET','/api/auth/me')['permissions']
if not request('GET','/api/books')['total']:
    request('POST','/api/admin/categories',{'name':'VNPAY Sandbox'})
    category=request('GET','/api/categories')[0]['id']
    request('POST','/api/admin/partners/authors',{'name':'BookUs Sandbox'})
    author=request('GET','/api/authors')[0]['id']
    request('POST','/api/admin/partners/publishers',{'name':'BookUs Test Publisher'})
    publisher=request('GET','/api/publishers')[0]['id']
    for title,price in [('Sach thu thanh toan Sandbox A',20000),('Sach thu thanh toan Sandbox B',50000)]:
        request('POST','/api/admin/books',{'title':title,'originalPrice':price,'salePrice':price,'stockQuantity':50,'isForSale':True,'publisherId':publisher,'selectedAuthorIds':[author],'selectedCategoryIds':[category],'description':'Du lieu kiem thu rieng. Khong phai don hang hay giao dich that.','coverImageUrl':'/images/books/clean-code.jpg'})
customer=settings['SandboxCustomer'];token=None
try:request('POST','/api/auth/login',{'email':customer['Email'],'password':customer['Password']})
except urllib.error.HTTPError as error:
    if error.code!=401:raise
    request('POST','/api/auth/register',{'email':customer['Email'],'password':customer['Password'],'confirmPassword':customer['Password']})
assert request('GET','/api/books')['total']>=2
print('PASS isolated Sandbox catalog and customer ready; no checkout/payment endpoint called.')

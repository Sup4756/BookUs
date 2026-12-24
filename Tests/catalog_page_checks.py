"""Focused catalog presentation checks; no checkout, gateway or AI calls."""
import argparse,html,http.cookiejar,json,re,ssl,urllib.error,urllib.parse,urllib.request
from html.parser import HTMLParser
from pathlib import Path

parser=argparse.ArgumentParser();parser.add_argument('--output',required=True);args=parser.parse_args()
out=Path(args.output);checks=[]
class Client:
 def __init__(self):self.opener=urllib.request.build_opener(urllib.request.HTTPSHandler(context=ssl.create_default_context()),urllib.request.HTTPCookieProcessor(http.cookiejar.CookieJar()))
 def request(self,path,frontend=False,method='GET',data=None,status=200):
  url=('https://localhost:7486' if frontend else 'https://localhost:7286')+path
  req=urllib.request.Request(url,headers={'Content-Type':'application/json'},method=method,data=json.dumps(data).encode() if data is not None else None)
  try:
   with self.opener.open(req,timeout=20) as response:code=response.status;body=response.read()
  except urllib.error.HTTPError as error:code=error.code;body=error.read()
  assert code==status,f'{method} {path}: expected{status}, got{code}'
  return body.decode() if frontend else (json.loads(body) if body else None)
class Catalog(HTMLParser):
 def __init__(self,text):super().__init__();self.cards=[];self.links=[];self.card=None;self.feed(text)
 def handle_starttag(self,tag,attrs):
  a=dict(attrs);classes=a.get('class','').split()
  if tag=='article' and 'book-card' in classes:self.card={'id':None,'buy':False}
  if tag=='a':
   self.links.append(a.get('href',''))
   if self.card is not None and 'book-card__link' in classes:self.card['id']=int(re.search(r'/([0-9]+)$',a['href']).group(1))
  if self.card is not None and tag=='button' and 'book-card__btn' in classes:self.card['buy']='disabled' not in a
 def handle_endtag(self,tag):
  if tag=='article' and self.card is not None:self.cards.append(self.card);self.card=None
def check(value,name):assert value,name;checks.append(name)
c=Client();api=c.request('/api/books?pageSize=100');books={b['id']:b for b in api['items']};total=api['total']
check(all(c.request(f'/api/books/{i}')['stockQuantity']>0 for i in range(58,66)),'eight replacement books have demo inventory')
check(sum(b['stockQuantity']==0 for b in books.values())>=2,'several public out-of-stock examples remain')
for page in (1,2,(total+11)//12):
 rendered=c.request('/Books?PageIndex='+str(page),frontend=True);catalog=Catalog(rendered)
 expected=c.request(f'/api/books?page={page}&pageSize=12')['items']
 check([x['id'] for x in catalog.cards]==[b['id'] for b in expected],f'page{page}: rendered IDs match12-book API page')
 check(f'{(page-1)*12+1}–{(page-1)*12+len(expected)}' in html.unescape(rendered),f'page{page}: result range is correct')
 check(all(x['buy']==(books[x['id']]['stockQuantity']>0) for x in catalog.cards),f'page{page}: purchase buttons follow actual stock')
sample=c.request('/api/books/58')
queries=[('Q=Nguy%E1%BB%85n%20Nh%E1%BA%ADt%20%C3%81nh','q='+urllib.parse.quote('Nguyễn Nhật Ánh')),
 ('CategoryId='+str(sample['categories'][0]['categoryId']),'categoryId='+str(sample['categories'][0]['categoryId'])),
 ('AuthorId='+str(sample['authors'][0]['authorId']),'authorId='+str(sample['authors'][0]['authorId'])),
 ('PublisherId='+str(sample['publisherId']),'publisherId='+str(sample['publisherId'])),
 ('MinPrice=50000&MaxPrice=100000','minPrice=50000&maxPrice=100000'),('Sort=priceAsc','sort=priceAsc'),
 ('Sort=priceDesc','sort=priceDesc'),('Sort=rating','sort=rating'),('InStock=true','inStock=true')]
for front,back in queries:
 rendered=c.request('/Books?'+front,frontend=True);catalog=Catalog(rendered)
 expected=c.request('/api/books?pageSize=12&'+back)['items']
 check([x['id'] for x in catalog.cards]==[b['id'] for b in expected],'search/filter/sort retained: '+front)
 if c.request('/api/books?pageSize=12&'+back)['total']>12:
  next_links=[x for x in catalog.links if urllib.parse.parse_qs(urllib.parse.urlsplit(x).query).get('pageIndex')==['2']]
  check(bool(next_links),'filtered pagination retains a next-page link: '+front)
for page in (1,2):
 catalog=Catalog(c.request(f'/Books?MinRating=0&PageIndex={page}',frontend=True))
 expected=c.request(f'/api/books?pageSize=12&page={page}')['items']
 check([x['id'] for x in catalog.cards]==[b['id'] for b in expected],f'rating-filter branch paginates12 on page{page}')
for identifier in range(58,66):
 detail=c.request(f'/Books/Details/{identifier}',frontend=True)
 check('?handler=AddToCart' in detail and '?handler=BuyNow' in detail,f'new book{identifier} detail exposes buy/add actions')
zero=next(b['id'] for b in books.values() if b['stockQuantity']==0)
detail=c.request(f'/Books/Details/{zero}',frontend=True)
check('?handler=BuyNow' not in detail and '?handler=AddToCart' not in detail,'out-of-stock detail keeps purchase actions hidden')
c.request('/Books?PageIndex=2147483647',frontend=True,status=400);check(True,'pagination overflow rejected without500')
for identifier in (9,11,12,13,14,20,29,34,40):c.request(f'/api/books/{identifier}',status=404)
check(True,'historical/hidden books remain unavailable publicly')
# Rejected cart requests roll back their own transaction; no successful cart/order is created.
c.request('/api/cart/items',method='PUT',data={'bookId':58,'quantity':books[58]['stockQuantity']+1},status=400)
c.request('/api/cart/items',method='PUT',data={'bookId':zero,'quantity':1},status=400)
c.request('/api/cart/items',method='PUT',data={'bookId':11,'quantity':1},status=400)
check(True,'Backend still rejects excess stock, zero stock and archived-book cart mutations')
(out/'catalog-page-results.json').write_text(json.dumps({'passed':len(checks),'checks':checks},ensure_ascii=False,indent=2),encoding='utf-8')
print(f'Focused catalog checks: {len(checks)} PASS; no checkout or gateway calls.')

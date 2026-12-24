"""Fail closed on missing/placeholder cloud configuration; never print secret values."""
import re,sys
from pathlib import Path
values={}
for line in Path(sys.argv[1]).read_text(encoding='utf-8-sig').splitlines():
    line=line.strip()
    if not line or line.startswith('#'):continue
    key,sep,value=line.partition('=')
    if sep:values[key.strip()]=value.strip().strip('"\'')
errors=[]
for key in ['WEB_DOMAIN','API_DOMAIN','ACME_EMAIL','SQL_SA_PASSWORD','SQL_APP_PASSWORD','JWT_SIGNING_KEY']:
    value=values.get(key,'')
    if not value or any(marker in value.upper() for marker in ['REPLACE_','YOUR_','EXAMPLE.COM']):errors.append(key)
for key in ['WEB_DOMAIN','API_DOMAIN']:
    if not re.fullmatch(r'[a-zA-Z0-9](?:[a-zA-Z0-9.-]*\.)[a-zA-Z]{2,}',values.get(key,'')):errors.append(key)
if values.get('WEB_DOMAIN')==values.get('API_DOMAIN'):errors.append('distinct WEB_DOMAIN/API_DOMAIN')
for key in ['SQL_SA_PASSWORD','SQL_APP_PASSWORD']:
    value=values.get(key,'')
    if not re.fullmatch(r'[A-Za-z0-9_@%+=!.-]{20,128}',value) or not all(any(test(c) for c in value) for test in [str.islower,str.isupper,str.isdigit]):errors.append(key)
if values.get('SQL_SA_PASSWORD')==values.get('SQL_APP_PASSWORD'):errors.append('distinct SQL passwords')
if len(values.get('JWT_SIGNING_KEY',''))<64 or len(set(values.get('JWT_SIGNING_KEY','')))<10:errors.append('JWT_SIGNING_KEY')
if bool(values.get('VNPAY_TMN_CODE'))!=bool(values.get('VNPAY_HASH_SECRET')):errors.append('complete VNPAY pair or both empty')
if errors:raise SystemExit('Invalid cloud configuration fields: '+', '.join(sorted(set(errors))))
print('Cloud configuration validated; no secret values printed.')

"""Extract a geographic campaign-planning extent; not a historical political boundary."""
import json, hashlib, requests
from pathlib import Path
out=Path('Assets/Sigilla/Art/Geography')
url='https://raw.githubusercontent.com/nvkelso/natural-earth-vector/master/geojson/ne_10m_admin_0_countries.geojson'
r=requests.get(url,timeout=(15,80));r.raise_for_status()
d=r.json()
features=[f for f in d['features'] if f['properties'].get('ADM0_A3')=='GRC' or f['properties'].get('ADMIN')=='Greece']
assert len(features)==1
(out/'GreeceCampaignScope.geojson').write_text(json.dumps({'type':'FeatureCollection','features':[{'type':'Feature','properties':{'name':'Greece'},'geometry':features[0]['geometry']}]},separators=(',',':')),encoding='utf-8')
p=out/'provenance.json';data=json.loads(p.read_text(encoding='utf-8'))
data['campaignScope']={'source':url,'sha256':hashlib.sha256(r.content).hexdigest(),'license':'https://www.naturalearthdata.com/about/terms-of-use/','usage':'Modern Greek geographical extent only to mark campaign planning territory versus neighboring context. The game terrain has no modern political walls; historical political boundaries are not asserted.'}
p.write_text(json.dumps(data,indent=2),encoding='utf-8')

import sys,UnityPy
sys.path.insert(0,'app/converter/recomp')
import h3mod as h
b=h.CoreBase(h.Content('recompdata/game/Content'))
d={x.path_id:x for x in UnityPy.load(h.Content('recompdata/game/Content').read('footlong.base')).objects}
def objs(n):return [d[i].read_typetree() for i in b.by_script.get(b.scripts['Footlong.'+n],[])]
levels=objs('FacilityLevel')
import re,collections
chosen={'extref://footlong.base/Round_'+s for s in re.findall(r'Root \+ "([^"]+)"',open('ModDev/DispenserAmmo/Plugin.cs').read())}
groups=collections.defaultdict(dict)
ps={x['RefId']['_refId']:x for x in objs('Ballistics.Content.ProjectileDefinition')}
vend=set(b.by_script[b.scripts['Footlong.Content.ItemVendableDef']])
rd=set(b.by_script[b.scripts['Footlong.Content.ItemRoundDef']])
for x in objs('Content.ItemDef'):
 for p in x['_propertiesList']:
  i=p['m_PathID']
  if i in rd:
   r=d[i].read_typetree();n=x['RefId']['_refId'].split('/')[-1]
   ref=x['RefId']['_refId']
   groups[r['_parentType']['_refId']][ref]=r
   if ref in chosen:
    assert vend.intersection(j['m_PathID'] for j in x['_propertiesList'])
    assert not r['_properties']&128
def energy(r):return r['_numProjectiles']*ps[r['_projectileDef']['_refId']]['Shape']['MassKg']*r['_baseProjectileVelocity']**2/2
count=0
for k,a in groups.items():
 match=chosen.intersection(a)
 assert len(match)==1,(k,match)
 item=match.pop()
 if any('_FMJ_' in y for y in a):assert '_FMJ_' in item
 buck={y:energy(r) for y,r in a.items() if 'Buck' in y and not r['_properties']&128}
 if buck:
  assert item==min(buck,key=buck.get)
  print(item.split('/')[-1],round(buck[item]))
 count+=any(r['_properties']&128 for r in a.values())
assert len(groups)==len(chosen)
print(len(groups),'round types passed;',count,'frangible defaults replaced')


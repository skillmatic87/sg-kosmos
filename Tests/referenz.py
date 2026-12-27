"""Nur Entwicklung. Erstellt die Prüfdaten aus dem unveränderten Python-Rechner."""
import sys
import json
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[2]))
from rezeptkatalog import Catalog, MAX_AMOUNT
from produktionsplan import produce

c = Catalog()
cases = []
def reference(r, target, amount, board=False, choices=None):
    p = produce(c, r, target, amount, choices, board)
    cases.append(dict(root=r.key, target=target, amount=amount, board=board, choices=choices or {},
        steps=[[s.recipe.key, s.plan.runs] for s in p.steps], raw=p.raw, made=p.made, used=p.used,
        remaining=p.remaining, sources={n:s.key for n,s in p.sources.items()}, credits=p.credits, seconds=p.seconds))
for r in c.ordered:
    for target, n in r.outputs:
        for board in (False,True):
            for amount in (1,n+1,MAX_AMOUNT):
                reference(r,target,amount,board)
    target = r.outputs[0][0]
    for name in produce(c,r,target,4).sources:
        for source in c.makes[name]:
            reference(r,target,4,choices={name:source.key})
print(len(cases),"Vergleichsfälle")
Path(__file__).with_name("Vergleich.json").write_text(json.dumps(cases,ensure_ascii=False),encoding="utf-8")

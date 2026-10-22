#!/usr/bin/env python3
"""Trace every From localizer through original native parents and adjacent text.

Read-only evidence extraction. No translated wording, game execution or asset edits.
"""
import hashlib
import json
import struct
import os
import subprocess
from pathlib import Path
import UnityPy

ROOT = Path(__file__).resolve().parents[1]
DATA = Path('/Applications/This Is the Police.app/Contents/Resources/Data')
ASSETS = ROOT / 'localization/assets'
OUT = ROOT / 'localization/review/from-ui-context.json'

def sha(path):return hashlib.sha256(Path(path).read_bytes()).hexdigest()
def read(path):return json.loads(Path(path).read_text())

def main():
    if any(path.exists() for path in [OUT, OUT.with_name('from-label-context.json'), OUT.with_name('from-consumer-bodies.json')]):raise ValueError('Preserve immutable evidence')
    bindings = [row for row in read(ASSETS / 'ui-localizers.json') if row['data'].get('TextId') == 'From']
    assert len(bindings) == 10
    installed = {row['path']: row['sha256'] for row in read(ASSETS / 'installation-files.json')}
    inputs = {}
    for name in sorted({row['asset'] for row in bindings} | {'globalgamemanagers.assets', 'Managed/Assembly-CSharp.dll'}):
        assert sha(DATA / name) == installed[name], name
        inputs[str(DATA / name)] = installed[name]
    for name in ['ui-localizers.json', 'ui-initial-values.json', 'ui-additional-initial-values.json']:
        inputs[str(ASSETS / name)] = sha(ASSETS / name)
    scripts = {obj.path_id: obj.read_typetree()['m_ClassName'] for obj in UnityPy.load(str(DATA / 'globalgamemanagers.assets')).objects if obj.type.name == 'MonoScript'}
    texts = {(row['asset'], row['pathId']): row for name in ['ui-initial-values.json', 'ui-additional-initial-values.json'] for row in read(ASSETS / name)}
    traces = []
    for asset in sorted({row['asset'] for row in bindings}):
        objects = {obj.path_id: obj for obj in UnityPy.load(str(DATA / asset)).objects}
        def component_kind(obj):
            if obj.type.name != 'MonoBehaviour':return obj.type.name
            fid, pid = struct.unpack_from('<iq', obj.get_raw_data(), 16)
            external = Path(obj.assets_file.externals[fid - 1].path).name if fid else asset
            return scripts.get(pid, 'UNKNOWN') if external == 'globalgamemanagers.assets' else 'MonoBehaviour@' + external + ':' + str(pid)
        def node(pid):
            tree = objects[pid].read_typetree()
            components = []
            transform = None
            for _, pointer in tree['m_Component']:
                assert pointer['m_FileID'] == 0
                obj = objects[pointer['m_PathID']]
                component = dict(pathId=obj.path_id, kind=component_kind(obj))
                if (asset, obj.path_id) in texts:
                    value = texts[(asset, obj.path_id)]['data']
                    component['originalText'] = value.get('m_text', value.get('m_Text'))
                components.append(component)
                if obj.type.name in ['RectTransform', 'Transform']:transform = obj.read_typetree()
            assert transform is not None
            return dict(gameObjectPathId=pid, name=tree['m_Name'], active=tree['m_IsActive'], components=components), transform
        for binding in [row for row in bindings if row['asset'] == asset]:
            pointer = binding['data']['m_GameObject'];assert pointer['m_FileID'] == 0
            current = pointer['m_PathID'];chain = [];seen = set();parent = None
            while current:
                assert current not in seen;seen.add(current)
                record, transform = node(current);chain.append(record)
                father = transform['m_Father'];assert father['m_FileID'] == 0
                if not father['m_PathID']:break
                parent = objects[father['m_PathID']].read_typetree()
                go = parent['m_GameObject'];assert go['m_FileID'] == 0
                current = go['m_PathID']
            # Siblings of the label contain the associated sender/origin value.
            label_transform = node(pointer['m_PathID'])[1]
            father = label_transform['m_Father'];assert father['m_FileID'] == 0 and father['m_PathID']
            parent_transform = objects[father['m_PathID']].read_typetree()
            siblings = []
            for child in parent_transform['m_Children']:
                assert child['m_FileID'] == 0
                child_go = objects[child['m_PathID']].read_typetree()['m_GameObject'];assert child_go['m_FileID'] == 0
                siblings.append(node(child_go['m_PathID'])[0])
            traces.append(dict(asset=asset, localizerPathId=binding['pathId'], textPathId=binding['data']['Text']['m_PathID'], path='/'.join(row['name'] for row in reversed(chain)), chainFromLabel=chain, siblingObjects=siblings))
    assert len(traces) == len(bindings)
    OUT.write_text(json.dumps(dict(inputs=inputs, localizerCount=len(traces), traces=traces, acceptance='Original hierarchy, components and adjacent English text only. Translation author must choose and genuinely review target wording; no runtime/editorial acceptance inferred.'), ensure_ascii=False, indent=2) + '\n')
    write_consumer_context(traces)
    for trace in traces:
        print(trace['asset'], trace['localizerPathId'], trace['path'], [(node['name'], [component['originalText'] for component in node['components'] if 'originalText' in component]) for node in trace['siblingObjects']])

def write_consumer_context(traces):
    dotnet = Path('/opt/homebrew/Cellar/dotnet@8/8.0.131/libexec/dotnet')
    tool = ROOT / 'scripts/ru-consumer-inspect/bin/Debug/net8.0/ConsumerInspect.dll'
    assembly = DATA / 'Managed/Assembly-CSharp.dll'
    checks = []
    targets = ['SendCopDispatchWindow::OnInitialize', 'MafiaWarsDispatchWindow::OnInitialize',
               'MoneyRecievedWindow::Show', 'InvestigationReportWindow::Initialize',
               'GenericMessageWindow::Show', 'GangMemberArrestRewardWindow::Initialize']
    for target in targets:
        data = json.loads(subprocess.check_output([str(dotnet), str(tool), str(assembly), 'body:' + target],
                         env=dict(os.environ, DOTNET_ROOT=str(dotnet.parent)), text=True))
        if not data['matches']:raise ValueError('Original consumer absent: ' + target)
        checks.append(data)
    il = OUT.with_name('from-consumer-bodies.json')
    il.write_text(json.dumps(checks, indent=2) + '\n')
    bindings = []
    for trace in traces:
        values = [component['originalText'] for node in trace['siblingObjects'] if node['name'] != 'From'
                  for component in node['components'] if component.get('originalText')]
        if len(values) != 1:raise ValueError('Ambiguous adjacent sender field')
        bindings.append(dict(asset=trace['asset'], localizerPathId=trace['localizerPathId'],
                             textPathId=trace['textPathId'], path=trace['path'], adjacentOriginalSenderValue=values[0]))
    summary = dict(schemaVersion=1, sourceKey='From', sourceText='From:',
        sourceFinding='This shared label introduces the sender/origin of a message, assignment, payment or investigation report, beside a person/organization name. It is not a starting amount, price, date or range. All ten exact UITextLocalizer bindings have an adjacent sender-name value. Choose and genuinely review your own locale wording directly from this English source meaning; retain the source colon.',
        nativeBindings=bindings,
        consumerEvidence={
            'SendCopDispatchWindow.OnInitialize':'From.text receives SendCopAssignment.From.',
            'MafiaWarsDispatchWindow.OnInitialize':'Sender.text receives MafiaWarsAssignment.Sender.',
            'MoneyRecievedWindow.Show':'Sender.text receives the string sender parameter.',
            'InvestigationReportWindow':'From.text receives InvestigationReportFromField formatted with LeadDetective.Surname; sender field is hidden when unavailable.',
            'GenericMessageWindow.Show':'From.text receives the from parameter; the sender overlay is hidden when empty.',
            'GangMemberArrestRewardWindow.Initialize':'Sender.text receives SalarySender.'},
        evidence={str(OUT):sha(OUT), str(il):sha(il), str(assembly):sha(assembly)},
        limits='Original static source/consumer evidence, not rendering, independent audit or release acceptance. No target wording supplied.')
    OUT.with_name('from-label-context.json').write_text(json.dumps(summary, ensure_ascii=False, indent=2) + '\n')

if __name__ == '__main__':main()

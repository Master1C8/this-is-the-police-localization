#!/usr/bin/env python3
"""Regression controls for nine-slot binary deltas with overlapping old/new values."""
from pathlib import Path
import copy
import importlib.util

ROOT=Path(__file__).resolve().parents[1]
def load(name,file):
    spec=importlib.util.spec_from_file_location(name,ROOT/'scripts'/file);m=importlib.util.module_from_spec(spec);spec.loader.exec_module(m);return m
def main():
    p=load('patches','build-ru-binary-payload.py');e=load('text','prepare-localization-assets.py')
    count=0
    for old_value,new_value in [('AB','ABA'),('ABA','AB'),('Ж','ЖЖ'),('ЖЖ','Ж')]:
        old={'headerHex':'00'*28,'name':'TextDatabase','rows':[{'id':'X','ordinal':0,'values':['original-'+str(i) for i in range(8)]+[old_value]},{'id':'Y','ordinal':1,'values':['other-'+str(i) for i in range(8)]+['unchanged']}],'languages':[10,15,30,14,28,34,6,22,1000],'defaultLanguage':10}
        new=copy.deepcopy(old);new['rows'][0]['values'][8]=new_value;new['languages'][8]=1003
        a=e.encode_text(old);b=e.encode_text(new);old_file=b'A'*123+a;new_file=b'B'*57+b
        spans=p.text_database_spans(a,b,123,57)
        reconstructed=b''.join((old_file if kind=='copy' else new_file)[offset:offset+length] for kind,offset,length in spans)
        assert reconstructed==b and e.parse_text(reconstructed,expected_slots=9)==new
        wrong=copy.deepcopy(new);wrong['rows'][0]['values'][3]='unauthorized original change'
        try:p.text_database_spans(a,e.encode_text(wrong),123,57)
        except AssertionError as ex:assert 'Original language columns changed' in str(ex)
        else:raise AssertionError('Wrong original-language change accepted')
        count+=2
    print(f'Passed {count} binary-span controls; positive reconstruction and exact original-column rejection')
if __name__=='__main__':main()

# Yayindaki guvenlik kurallarini siralama_test tablosunda sinar. Depo kokunden: python3 Firebase/kural_testi.py

import json,subprocess,datetime,time,sys
g=json.load(open('Assets/google-services.json')); K=g['client'][0]['api_key'][0]['current_key']; P=g['project_info']['project_id']
I='https://identitytoolkit.googleapis.com/v1/accounts:'; D=f'projects/{P}/databases/(default)/documents'; F='https://firestore.googleapis.com/v1/'
def c(u,b,t=None):
    a=['curl','-s','-g','-m','20','-H','Content-Type: application/json']+(['-H','Authorization: Bearer '+t] if t else [])+['-d',json.dumps(b),u]
    return json.loads(subprocess.run(a,capture_output=True,text=True).stdout or '{}')
def giris(): r=c(I+'signUp?key='+K,{'returnSecureToken':True}); return r['idToken'],r['localId']
def yaz(t,uid,donem,kaz,bah,ad='ACE#1234',ulke='TR',ek=None,zaman=True,kok='siralama_test'):
    f={'ad':{'stringValue':ad},'ulke':{'stringValue':ulke},'kazanc':{'integerValue':str(kaz)},'bahis':{'integerValue':str(bah)}}
    if ek: f.update(ek)
    w={'update':{'name':f'{D}/{kok}/{donem}/oyuncular/{uid}','fields':f}}
    if zaman: w['updateTransforms']=[{'fieldPath':'guncelleme','setToServerValue':'REQUEST_TIME'}]
    r=c(F+D+':commit',{'writes':[w]},t); return r.get('error',{}).get('status','OK')
n=datetime.datetime.now(datetime.timezone.utc).date(); H='H-'+str(n-datetime.timedelta(n.weekday())); A='A-'+str(n.replace(day=1)); Y='Y-'+str(n.replace(month=1,day=1))
gel='H-'+str(n-datetime.timedelta(n.weekday())+datetime.timedelta(7)); eski='H-'+str(n-datetime.timedelta(n.weekday())-datetime.timedelta(21)); sali='H-'+str(n-datetime.timedelta(n.weekday())-datetime.timedelta(6))
t,u=giris(); t2,u2=giris(); hata=0
def T(ad,sonuc,izin):
    global hata; ok=(sonuc=='OK')==izin and (izin or sonuc=='PERMISSION_DENIED'); hata+=not ok; print('OK  ' if ok else 'HATA',ad,'->',sonuc)
try:
    ilk=yaz(t,u,H,45,5); T('hafta: normal puan',ilk,True)
    if ilk!='OK': print('ilk yazma geçmedi: kurallar yayınlanmamış olabilir'); sys.exit()
    T('ay',yaz(t,u,A,45,5),True); T('yil',yaz(t,u,Y,45,5),True)
    T('puan artisi',yaz(t,u,H,90,15),True); T('ayni gonderim tekrar',yaz(t,u,H,90,15),True)
    T('puani dusurme',yaz(t,u,H,10,15),False); T('aniden 1 milyon bahis',yaz(t,u,H,90,1000000),False); T('aniden dev kazanc',yaz(t,u,H,900000,20),False)
    T('baskasinin puanini yazma',yaz(t2,u,H,95,20),False); T('girissiz yazma',yaz(None,u,H,95,20),False)
    T('gelecek hafta',yaz(t2,u2,gel,45,5),False); T('3 hafta onceki',yaz(t2,u2,eski,45,5),False); T('sali baslayan hafta',yaz(t2,u2,sali,45,5),False); T('bozuk donem',yaz(t2,u2,'hepsi',45,5),False)
    T('kotu ad',yaz(t2,u2,H,45,5,ad='<b>kufur</b>'),False); T('kotu ulke',yaz(t2,u2,H,45,5,ulke='turkiye'),False); T('fazladan alan',yaz(t2,u2,H,45,5,ek={'x':{'integerValue':'1'}}),False)
    T('eksi puan',yaz(t2,u2,H,-5,5),False); T('sunucu saati yok',yaz(t2,u2,H,45,5,zaman=False),False); T('ilk kayitta 2 milyon bahis',yaz(t2,u2,H,45,2000000),False); T('baska tablo',yaz(t2,u2,H,45,5,kok='baska'),False)
    T('ikinci oyuncu DE',yaz(t2,u2,H,30,10,ulke='DE'),True)
    r=c(F+D+':commit',{'writes':[{'delete':f'{D}/siralama_test/{H}/oyuncular/{u}'}]},t); T('silme',r.get('error',{}).get('status','OK'),False)
    def sor(alan,ulke=None,tk=t):
        q={'from':[{'collectionId':'oyuncular'}],'orderBy':[{'field':{'fieldPath':alan},'direction':'DESCENDING'}],'limit':20}
        if ulke: q['where']={'fieldFilter':{'field':{'fieldPath':'ulke'},'op':'EQUAL','value':{'stringValue':ulke}}}
        return c(F+D+f'/siralama_test/{H}:runQuery',{'structuredQuery':q},tk)
    def durum(r):
        for x in r if isinstance(r,list) else [r]:
            if 'error' in x: return x['error']['status'],x['error']['message']
        return 'OK',[ (x['document']['fields']['kazanc']['integerValue'],x['document']['fields']['bahis']['integerValue']) for x in r if 'document' in x]
    s=durum(sor('kazanc')); T('dunya tablosu kazanc '+str(s[1])[:80],s[0],True); s=durum(sor('bahis')); T('dunya tablosu bahis',s[0],True)
    s=durum(sor('kazanc',tk=None)); T('girissiz okuma',s[0],False)
    for a in ('kazanc','bahis'): s=durum(sor(a,'TR')); print('ULKE',a,'->',s[0],s[1])
    print('hata =',hata)
finally:
    for x in (t,t2): c(I+'delete?key='+K,{'idToken':x})
    print('deneme hesaplari silindi')

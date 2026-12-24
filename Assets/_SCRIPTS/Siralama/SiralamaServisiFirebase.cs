using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using Firebase;
using Firebase.Auth;
using Firebase.Firestore;

// {kök}/{dönem}/oyuncular/{uid} → { ad, ulke, kazanc, bahis, guncelleme }
// Alan adları ve sınırlar Firebase/firestore.rules ile birlikte değişir.
public class SiralamaServisiFirebase : ISiralamaServisi
{
    // Editörde oynanan eller gerçek tabloya karışmasın.
#if UNITY_EDITOR
    const string KOK = "siralama_test", SIKAYET = "sikayetler_test";
#else
    const string KOK = "siralama", SIKAYET = "sikayetler";
#endif
    const int OKUMA_SURESI_MS = 10000;

    FirebaseFirestore _db;
    string _uid;
    HashSet<string> _yasakliAdlar = new HashSet<string>();
    DateTime _yasakliOkundu;

    public async Task<bool> Hazirla()
    {
        if (_uid != null) return true;
        try
        {
            if (await FirebaseApp.CheckAndFixDependenciesAsync() != DependencyStatus.Available) return false;
            var auth = FirebaseAuth.DefaultInstance;
            if (auth.CurrentUser == null) await auth.SignInAnonymouslyAsync();
            if (auth.CurrentUser == null) return false;
            if (_db == null)
            {
                _db = FirebaseFirestore.DefaultInstance;
                _db.Settings.PersistenceEnabled = false;   // kuyruk bizde (KAYIT_SIRALAMA), ikinci kuyruk olmasın
            }
            _uid = auth.CurrentUser.UserId;
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning("Siralama: baglanilamadi - " + e.GetBaseException().Message);
            return false;
        }
    }

    CollectionReference Oyuncular(string donem) => _db.Collection(KOK).Document(donem).Collection("oyuncular");

    public async Task<GONDERIM_SONUCU> Gonder(DONEM_SKORU s, string ad, string ulke)
    {
        if (!await Hazirla()) return GONDERIM_SONUCU.Ulasilamadi;
        try
        {
            await Oyuncular(s.donem).Document(_uid).SetAsync(new Dictionary<string, object>
            {
                { "ad", ad }, { "ulke", ulke }, { "kazanc", s.kazanc }, { "bahis", s.bahis },
                { "guncelleme", FieldValue.ServerTimestamp }
            });
            return GONDERIM_SONUCU.Tamam;
        }
        catch (Exception e)
        {
            Debug.LogWarning("Siralama: gonderilemedi " + s.donem + " - " + e.GetBaseException().Message);
            var f = e.GetBaseException() as FirestoreException;
            return f != null && f.ErrorCode == FirestoreError.PermissionDenied ? GONDERIM_SONUCU.Reddedildi : GONDERIM_SONUCU.Ulasilamadi;
        }
    }

    public async Task<SIRALAMA_SONUCU> Getir(string donem, SIRALAMA_TURU tur, string ulke, int adet, long benimPuanim)
    {
        try
        {
            var is_ = GetirIc(donem, tur == SIRALAMA_TURU.Kazanc ? "kazanc" : "bahis", ulke, adet, benimPuanim);
            if (await Task.WhenAny(is_, Task.Delay(OKUMA_SURESI_MS)) != is_)
            {
                _ = is_.ContinueWith(t => t.Exception, TaskContinuationOptions.OnlyOnFaulted);   // geç gelen hata yutulur
                return null;
            }
            return await is_;
        }
        catch (Exception e)
        {
            Debug.LogWarning("Siralama: okunamadi - " + e.GetBaseException().Message);
            return null;
        }
    }

    public bool AdYasakli(string ad) => _yasakliAdlar.Contains(ad);

    // siralama_ayar/yasakli → { adlar: [ ... ] }; Sinan konsoldan ekler, ad herkeste gizlenir. Tek belge = tek okuma.
    async Task YasaklilariOku()
    {
        if ((DateTime.UtcNow - _yasakliOkundu).TotalMinutes < 10) return;
        try
        {
            var b = await _db.Collection("siralama_ayar").Document("yasakli").GetSnapshotAsync();
            var adlar = b.Exists && b.ContainsField("adlar") ? b.GetValue<List<string>>("adlar") : new List<string>();
            _yasakliAdlar = new HashSet<string>(adlar);
            _yasakliOkundu = DateTime.UtcNow;
        }
        catch (Exception e) { Debug.LogWarning("Siralama: yasakli adlar okunamadi - " + e.GetBaseException().Message); }
    }

    // {hedef}_{şikâyet eden}: aynı kişi aynı adı bir kez şikâyet eder. Haftalık denetim durum == "bekliyor" olanları okuyacak.
    public async Task<bool> SikayetEt(SIRALAMA_SATIRI satir, string donem)
    {
        if (KAYIT_SIRALAMA.SikayetEdildi(satir.id, satir.ad)) return true;
        if (!await Hazirla()) return false;
        try
        {
            await _db.Collection(SIKAYET).Document(satir.id + "_" + _uid).SetAsync(new Dictionary<string, object>
            {
                { "hedef", satir.id }, { "ad", satir.ad }, { "sikayetci", _uid }, { "donem", donem },
                { "durum", "bekliyor" }, { "tarih", FieldValue.ServerTimestamp }
            });
            KAYIT_SIRALAMA.SetSikayetEdildi(satir.id, satir.ad);
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning("Siralama: sikayet gonderilemedi - " + e.GetBaseException().Message);
            return false;
        }
    }

    async Task<SIRALAMA_SONUCU> GetirIc(string donem, string alan, string ulke, int adet, long benimPuanim)
    {
        if (!await Hazirla()) return null;

        Query sorgu = Oyuncular(donem);
        if (ulke != null) sorgu = sorgu.WhereEqualTo("ulke", ulke);

        await YasaklilariOku();
        var sonuc = new SIRALAMA_SONUCU();
        var belgeler = await sorgu.OrderByDescending(alan).Limit(adet).GetSnapshotAsync();
        foreach (var b in belgeler.Documents)
        {
            string ad = b.ContainsField("ad") ? b.GetValue<string>("ad") : "?";
            bool gizli = AdYasakli(ad);
            sonuc.satirlar.Add(new SIRALAMA_SATIRI
            {
                id   = b.Id,
                ad   = gizli ? "PLAYER" : ad,
                gizli = gizli,
                ulke = b.ContainsField("ulke") ? b.GetValue<string>("ulke") : "XX",
                puan = b.ContainsField(alan) ? b.GetValue<long>(alan) : 0,
                ben  = b.Id == _uid
            });
        }

        int yerim = sonuc.satirlar.FindIndex(x => x.ben);
        if (yerim >= 0) sonuc.benimSiram = yerim + 1;
        else if (benimPuanim > 0)
        {
            // Benden yüksek kaç kişi var: sunucu sayar, belgeler inmez (kota dostu).
            // Sıralama yönü listeyle aynı: ülke filtresinde aynı bileşik indeksi kullansın.
            var sayim = await sorgu.WhereGreaterThan(alan, benimPuanim).OrderByDescending(alan).Count.GetSnapshotAsync(AggregateSource.Server);
            sonuc.benimSiram = sayim.Count + 1;
        }
        return sonuc;
    }
}

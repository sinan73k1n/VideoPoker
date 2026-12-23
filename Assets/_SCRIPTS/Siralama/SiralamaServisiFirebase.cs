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
    const string KOK = "siralama_test";
#else
    const string KOK = "siralama";
#endif
    const int OKUMA_SURESI_MS = 10000;

    FirebaseFirestore _db;
    string _uid;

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

    async Task<SIRALAMA_SONUCU> GetirIc(string donem, string alan, string ulke, int adet, long benimPuanim)
    {
        if (!await Hazirla()) return null;

        Query sorgu = Oyuncular(donem);
        if (ulke != null) sorgu = sorgu.WhereEqualTo("ulke", ulke);

        var sonuc = new SIRALAMA_SONUCU();
        var belgeler = await sorgu.OrderByDescending(alan).Limit(adet).GetSnapshotAsync();
        foreach (var b in belgeler.Documents)
        {
            sonuc.satirlar.Add(new SIRALAMA_SATIRI
            {
                ad   = b.ContainsField("ad") ? b.GetValue<string>("ad") : "?",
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

using System;
using UnityEngine;

public struct DONEM_SKORU
{
    public string donem;
    public int    kazanc, bahis;
}

// Sıralama modülünün kaydı. ⛔ Yalnız YENİ anahtarlar (SIRALAMA_*); KAYIT.cs'e dokunmaz.
// Her dönem türü için iki yuva: şimdiki dönem + dönem değişirken gönderilememiş önceki dönem.
// Sunucuya fark değil TOPLAM gider: aynı gönderim iki kez ulaşsa da puan şişmez.
public static class KAYIT_SIRALAMA
{
    const string ON = "SIRALAMA_";
    const string AD = "SIRALAMA_AD";
    const string ONCEKI = "ONCEKI_";
    const string AD_DEGISIM = "SIRALAMA_AD_DEGISIM";
    const string AD_SORULDU = "SIRALAMA_AD_SORULDU";
    const string SART = "SIRALAMA_SART";
    const string ENGELLI = "SIRALAMA_ENGELLI";   // "|kimlik|kimlik|"
    const string SIKAYET = "SIRALAMA_SIKAYET";   // "|kimlik:AD|"

    static readonly string[] _adlar = { "ACE", "KING", "QUEEN", "JACK", "JOKER", "ROYAL", "LUCKY", "SPADE", "HEART", "DIAMOND", "CLUB", "DEALER" };

    public static string GetAd()
    {
        string ad = PlayerPrefs.GetString(AD, "");
        if (ad == "")
        {
            ad = _adlar[UnityEngine.Random.Range(0, _adlar.Length)] + "#" + UnityEngine.Random.Range(1000, 10000);
            PlayerPrefs.SetString(AD, ad);
        }
        return ad;
    }

    public static void SetAd(string ad)
    {
        PlayerPrefs.SetString(AD, ad);
        PlayerPrefs.SetInt(AD_DEGISIM, GetAdDegisim() + 1);
    }

    // 0 = henüz kendi adını seçmedi (ilk seçim ücretsiz)
    public static int GetAdDegisim() => PlayerPrefs.GetInt(AD_DEGISIM, 0);

    // Ad penceresi sıralama ilk açıldığında bir kez kendiliğinden açılır; kapatan oyuncuya yeniden sorulmaz.
    public static bool AdSorulsun() => GetAdDegisim() == 0 && PlayerPrefs.GetInt(AD_SORULDU, 0) == 0;
    public static void SetAdSoruldu() => PlayerPrefs.SetInt(AD_SORULDU, 1);

    public static bool GetSartKabul() => PlayerPrefs.GetInt(SART, 0) == 1;
    public static void SetSartKabul() => PlayerPrefs.SetInt(SART, 1);

    public static bool Engelli(string id) => PlayerPrefs.GetString(ENGELLI, "|").Contains("|" + id + "|");

    public static void SetEngelli(string id, bool engelle)
    {
        if (Engelli(id) == engelle) return;
        string liste = PlayerPrefs.GetString(ENGELLI, "|");
        PlayerPrefs.SetString(ENGELLI, engelle ? liste + id + "|" : liste.Replace("|" + id + "|", "|"));
    }

    // Sunucu aynı şikâyeti ikinci kez almaz; oyuncuya "gitmedi" denmesin.
    public static bool SikayetEdildi(string id, string ad) => PlayerPrefs.GetString(SIKAYET, "|").Contains("|" + id + ":" + ad + "|");
    public static void SetSikayetEdildi(string id, string ad) => PlayerPrefs.SetString(SIKAYET, PlayerPrefs.GetString(SIKAYET, "|") + id + ":" + ad + "|");

    // Ayarlar'daki "kaydı sil" PlayerPrefs'i boşaltır. Sıralama kalmalı: sunucudaki puan silinmez ve geri gidemez
    // (yeni puanlar reddedilirdi), ayrıca silmek yeniden ücretsiz ad vermemeli. Dönen işlem silmeden SONRA çağrılır.
    public static Action Sakla()
    {
        Action geri = null;
        foreach (string a in new[] { AD, ENGELLI, SIKAYET }) SaklaYazi(a, ref geri);
        foreach (string a in new[] { AD_DEGISIM, AD_SORULDU, SART }) SaklaSayi(a, ref geri);
        foreach (var tur in DONEM.Hepsi)
            foreach (string y in new[] { Yuva(tur), Yuva(tur) + ONCEKI })
            {
                SaklaYazi(y + "DONEM", ref geri);
                SaklaYazi(y + "G_AD", ref geri);
                foreach (string a in new[] { "KAZANC", "BAHIS", "G_KAZANC", "G_BAHIS" }) SaklaSayi(y + a, ref geri);
            }
        return geri ?? (() => { });
    }

    static void SaklaYazi(string a, ref Action geri)
    {
        if (!PlayerPrefs.HasKey(a)) return;
        string v = PlayerPrefs.GetString(a);
        geri += () => PlayerPrefs.SetString(a, v);
    }

    static void SaklaSayi(string a, ref Action geri)
    {
        if (!PlayerPrefs.HasKey(a)) return;
        int v = PlayerPrefs.GetInt(a);
        geri += () => PlayerPrefs.SetInt(a, v);
    }

    public static void Ekle(int kazanc, int bahis, DateTime utc)
    {
        foreach (var tur in DONEM.Hepsi)
        {
            DonemiGuncelle(tur, utc);
            string y = Yuva(tur);
            Topla(y + "KAZANC", kazanc);
            Topla(y + "BAHIS", bahis);
        }
    }

    public static DONEM_SKORU GetSimdiki(DONEM_TURU tur, DateTime utc)
    {
        DonemiGuncelle(tur, utc);
        return Oku(Yuva(tur));
    }

    // Gönderilmeyi bekleyen skor; yoksa null. Önce eski dönem.
    public static DONEM_SKORU? GetBekleyen(DONEM_TURU tur, bool onceki, DateTime utc)
    {
        DonemiGuncelle(tur, utc);
        string y = Yuva(tur) + (onceki ? ONCEKI : "");
        return Bekliyor(y) || (!onceki && AdBekliyor(y)) ? Oku(y) : (DONEM_SKORU?)null;
    }

    // Gönderilen DEĞER yazılır: gönderim sürerken oynanan el varsa fark kalır, sonraki turda gider.
    public static void Gonderildi(DONEM_TURU tur, DONEM_SKORU s, string ad)
    {
        foreach (string y in new[] { Yuva(tur), Yuva(tur) + ONCEKI })
        {
            if (PlayerPrefs.GetString(y + "DONEM", "") != s.donem) continue;
            PlayerPrefs.SetInt(y + "G_KAZANC", s.kazanc);
            PlayerPrefs.SetInt(y + "G_BAHIS", s.bahis);
            PlayerPrefs.SetString(y + "G_AD", ad);
        }
    }

    // Eski dönem artık kabul edilmiyorsa (çok geç kaldı) bırakılır.
    public static void OncekiniBirak(DONEM_TURU tur) => PlayerPrefs.DeleteKey(Yuva(tur) + ONCEKI + "DONEM");

    static void DonemiGuncelle(DONEM_TURU tur, DateTime utc)
    {
        string y = Yuva(tur), yeni = DONEM.Anahtar(tur, utc), eski = PlayerPrefs.GetString(y + "DONEM", "");
        if (eski == yeni) return;
        if (eski != "" && Bekliyor(y)) Yaz(y + ONCEKI, Oku(y), PlayerPrefs.GetInt(y + "G_KAZANC", 0), PlayerPrefs.GetInt(y + "G_BAHIS", 0));
        Yaz(y, new DONEM_SKORU { donem = yeni }, 0, 0);
    }

    static string Yuva(DONEM_TURU tur) => ON + tur.ToString().ToUpperInvariant() + "_";

    static bool Bekliyor(string y)
    {
        if (PlayerPrefs.GetString(y + "DONEM", "") == "") return false;
        return PlayerPrefs.GetInt(y + "KAZANC", 0) != PlayerPrefs.GetInt(y + "G_KAZANC", 0)
            || PlayerPrefs.GetInt(y + "BAHIS", 0)  != PlayerPrefs.GetInt(y + "G_BAHIS", 0);
    }

    // Ad değişti: puan aynı olsa da şimdiki dönemlerin satırı yeni adla yeniden gider.
    static bool AdBekliyor(string y) =>
        PlayerPrefs.GetInt(y + "BAHIS", 0) > 0 && PlayerPrefs.GetString(y + "G_AD", "") != GetAd();

    static DONEM_SKORU Oku(string y) => new DONEM_SKORU
    {
        donem  = PlayerPrefs.GetString(y + "DONEM", ""),
        kazanc = PlayerPrefs.GetInt(y + "KAZANC", 0),
        bahis  = PlayerPrefs.GetInt(y + "BAHIS", 0)
    };

    static void Yaz(string y, DONEM_SKORU s, int gKazanc, int gBahis)
    {
        PlayerPrefs.SetString(y + "DONEM", s.donem);
        PlayerPrefs.SetInt(y + "KAZANC", s.kazanc);
        PlayerPrefs.SetInt(y + "BAHIS", s.bahis);
        PlayerPrefs.SetInt(y + "G_KAZANC", gKazanc);
        PlayerPrefs.SetInt(y + "G_BAHIS", gBahis);
    }

    static void Topla(string anahtar, int ekle)
    {
        long t = (long)PlayerPrefs.GetInt(anahtar, 0) + ekle;
        PlayerPrefs.SetInt(anahtar, t > int.MaxValue ? int.MaxValue : (int)t);
    }
}

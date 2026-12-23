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
        return Bekliyor(y) ? Oku(y) : (DONEM_SKORU?)null;
    }

    // Gönderilen DEĞER yazılır: gönderim sürerken oynanan el varsa fark kalır, sonraki turda gider.
    public static void Gonderildi(DONEM_TURU tur, DONEM_SKORU s)
    {
        foreach (string y in new[] { Yuva(tur), Yuva(tur) + ONCEKI })
        {
            if (PlayerPrefs.GetString(y + "DONEM", "") != s.donem) continue;
            PlayerPrefs.SetInt(y + "G_KAZANC", s.kazanc);
            PlayerPrefs.SetInt(y + "G_BAHIS", s.bahis);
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

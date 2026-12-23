using System;
using System.Globalization;

public enum DONEM_TURU { Hafta, Ay, Yil }

// Sıralama dönemi. Anahtar = tür + dönemin ilk günü (UTC): "H-2026-12-21", "A-2026-12-01", "Y-2026-01-01".
// Sıfırlama yok: yeni dönem yeni anahtardır, eskisi arşivde kalır.
// ⛔ Biçim yayından sonra DEĞİŞMEZ; aynı biçimi Firebase/firestore.rules da denetler.
public static class DONEM
{
    public static readonly DONEM_TURU[] Hepsi = { DONEM_TURU.Hafta, DONEM_TURU.Ay, DONEM_TURU.Yil };

    public static DateTime Baslangic(DONEM_TURU tur, DateTime utc)
    {
        switch (tur)
        {
            case DONEM_TURU.Hafta: return utc.Date.AddDays(-(((int)utc.DayOfWeek + 6) % 7));   // pazartesi
            case DONEM_TURU.Ay:    return new DateTime(utc.Year, utc.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            default:               return new DateTime(utc.Year, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        }
    }

    public static DateTime Bitis(DONEM_TURU tur, DateTime utc)
    {
        DateTime b = Baslangic(tur, utc);
        switch (tur)
        {
            case DONEM_TURU.Hafta: return b.AddDays(7);
            case DONEM_TURU.Ay:    return b.AddMonths(1);
            default:               return b.AddYears(1);
        }
    }

    public static string Anahtar(DONEM_TURU tur, DateTime utc)
    {
        string harf = tur == DONEM_TURU.Hafta ? "H-" : tur == DONEM_TURU.Ay ? "A-" : "Y-";
        return harf + Baslangic(tur, utc).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}

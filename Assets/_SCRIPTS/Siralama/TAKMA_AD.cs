using System.Text;

public enum AD_SONUCU { Uygun, Kisa, Uygunsuz, Ayni }

// Takma adın biçimi ve kelime filtresi. Biçimi Firebase/firestore.rules da denetler, birlikte değişir.
public static class TAKMA_AD
{
    public const int EN_AZ = 3, EN_COK = 12;

    // Adın içinde nerede geçerse geçsin yasak. Kısa kökler masum kelimelere takılır (CLASS, SCRAP) → alttaki listede.
    static readonly string[] _icinde =
    {
        "FUCK", "FUK", "SHIT", "BITCH", "CUNT", "NIGGER", "NIGGA", "FAGOT", "WHORE", "SLUT", "PUSSY", "ASSHOLE", "DICKHEAD",
        "PENIS", "VAGINA", "PORN", "HITLER", "BASTARD", "MOTHERF", "PEDOFIL", "PEDOPHIL", "BLOWJOB", "DILDO", "JIZZ",
        "OROSPU", "SIKTIR", "SIKER", "SIKIS", "SIKEYIM", "SIKIM", "AMCIK", "AMINAKOY", "YARAK", "YARRAK", "PEZEVENK", "KAHPE",
        "GOTVEREN", "IBNE", "GAVAT", "TASAK", "TASSAK", "SEREFSIZ",
        "MIERDA", "CABRON", "PENDEJO", "CARALHO", "BUCETA", "SCHEISSE", "HURENSOHN", "FOTZE", "SALOPE",
        "ENCULE", "CAZZO", "STRONZO", "VAFFANCULO", "KURWA", "PIZDA", "SUKABLYAT", "BLYAT"
    };

    // Yalnız tek başına kelime olarak yasak.
    static readonly string[] _kelime =
    {
        "ASS", "SEX", "SEXY", "RAPE", "RAPIST", "NAZI", "DICK", "COCK", "CUM", "TITS", "FAG", "KKK", "SS", "ISIS", "ANAL", "ANUS", "PEDO",
        "AMK", "AQ", "AMQ", "OC", "SIK", "PIC", "PICLER", "GOT", "MERDE", "HURE", "PUTA", "PUTO",
        "ADMIN", "MODERATOR", "GOOGLE", "PLAYER", "BLOCKED", "SYSTEM"
    };

    // Yazılanı izinli harflere çevirir: büyük harf, rakam, tek boşluk.
    public static string Duzelt(string ham)
    {
        var sb = new StringBuilder();
        foreach (char c in (ham ?? "").Normalize(NormalizationForm.FormD))
        {
            char b = c == 'ı' ? 'I' : char.ToUpperInvariant(c);
            bool harf = (b >= 'A' && b <= 'Z') || (b >= '0' && b <= '9');
            bool bosluk = (b == ' ' || b == '_' || b == '-' || b == '.') && sb.Length > 0 && sb[sb.Length - 1] != ' ';
            if (harf) sb.Append(b);
            else if (bosluk) sb.Append(' ');
            if (sb.Length == EN_COK) break;
        }
        return sb.ToString().Trim();
    }

    public static AD_SONUCU Denetle(string ad, string simdiki)
    {
        if (ad.Length < EN_AZ) return AD_SONUCU.Kisa;
        if (ad == simdiki) return AD_SONUCU.Ayni;
        return Uygunsuz(ad) ? AD_SONUCU.Uygunsuz : AD_SONUCU.Uygun;
    }

    static bool Uygunsuz(string ad)
    {
        string harfli = RakamiHarfYap(ad);
        string bitisik = harfli.Replace(" ", "");
        string sade = Tekrarsiz(bitisik);
        foreach (string k in _icinde)
            if (bitisik.Contains(k) || sade.Contains(k)) return true;

        foreach (string k in _kelime)
        {
            if (bitisik == k) return true;
            foreach (string metin in new[] { ad, harfli })
                foreach (string parca in metin.Split(' '))
                    if (parca == k || parca.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9') == k) return true;
        }
        return false;
    }

    // F4CK, SH1T gibi yazımlar
    static string RakamiHarfYap(string s) =>
        s.Replace('0', 'O').Replace('1', 'I').Replace('3', 'E').Replace('4', 'A').Replace('5', 'S').Replace('7', 'T').Replace('8', 'B');

    static string Tekrarsiz(string s)
    {
        var sb = new StringBuilder();
        foreach (char c in s) if (sb.Length == 0 || sb[sb.Length - 1] != c) sb.Append(c);
        return sb.ToString();
    }
}

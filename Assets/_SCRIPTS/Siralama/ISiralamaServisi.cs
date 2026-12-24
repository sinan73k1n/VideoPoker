using System.Collections.Generic;
using System.Threading.Tasks;

public enum SIRALAMA_TURU { Kazanc, Bahis }
public enum GONDERIM_SONUCU { Tamam, Reddedildi, Ulasilamadi }

public class SIRALAMA_SATIRI
{
    public string id, ad, ulke;
    public long   puan;
    public bool   ben, gizli;   // gizli = adı yasaklandı, "PLAYER" görünür
}

public class SIRALAMA_SONUCU
{
    public List<SIRALAMA_SATIRI> satirlar = new List<SIRALAMA_SATIRI>();
    public long benimSiram;   // 0 = bu dönemde puanım yok
}

// Sıralamanın arkasındaki sunucu. Oyun ve ekran yalnız bunu tanır; Firebase değişirse tek sınıf değişir.
public interface ISiralamaServisi
{
    Task<bool> Hazirla();
    Task<GONDERIM_SONUCU> Gonder(DONEM_SKORU skor, string ad, string ulke);
    // ulke null = dünya. Ulaşılamazsa null döner.
    Task<SIRALAMA_SONUCU> Getir(string donem, SIRALAMA_TURU tur, string ulke, int adet, long benimPuanim);
    Task<bool> SikayetEt(SIRALAMA_SATIRI satir, string donem);
    bool AdYasakli(string ad);
}

public class SiralamaServisiYok : ISiralamaServisi
{
    public Task<bool> Hazirla() => Task.FromResult(false);
    public Task<GONDERIM_SONUCU> Gonder(DONEM_SKORU skor, string ad, string ulke) => Task.FromResult(GONDERIM_SONUCU.Ulasilamadi);
    public Task<SIRALAMA_SONUCU> Getir(string donem, SIRALAMA_TURU tur, string ulke, int adet, long benimPuanim) => Task.FromResult<SIRALAMA_SONUCU>(null);
    public Task<bool> SikayetEt(SIRALAMA_SATIRI satir, string donem) => Task.FromResult(false);
    public bool AdYasakli(string ad) => false;
}

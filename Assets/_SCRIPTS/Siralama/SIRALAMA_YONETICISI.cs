using System;
using System.Threading.Tasks;
using UnityEngine;

// Prefab olarak sahneye konur; yoksa / silinirse oyun aynen çalışır (tek bağ OYUN_OLAYLARI).
// Puan önce telefona yazılır, sunucuya toplu gider: internet yoksa birikir, kaybolmaz.
public class SIRALAMA_YONETICISI : MonoBehaviour
{
    public static SIRALAMA_YONETICISI instance;

    [SerializeField] float _gonderimAraligi = 300f;   // sn

    ISiralamaServisi _servis = new SiralamaServisiYok();
    float _sonGonderim;
    Task  _gonderim;
    bool  _tekrar;

    public ISiralamaServisi Servis => _servis;

    void Awake()
    {
        instance = this;
        _servis = new SiralamaServisiFirebase();
    }

    void OnEnable()
    {
        OYUN_OLAYLARI.ElBasladi += HandleElBasladi;
        OYUN_OLAYLARI.ElBitti   += HandleElBitti;
    }

    void OnDisable()
    {
        OYUN_OLAYLARI.ElBasladi -= HandleElBasladi;
        OYUN_OLAYLARI.ElBitti   -= HandleElBitti;
    }

    void Start() => GonderBaslat();

    void Update()
    {
        if (Time.unscaledTime - _sonGonderim >= _gonderimAraligi) GonderBaslat();
    }

    void OnApplicationPause(bool duraklatildi)
    {
        if (duraklatildi) GonderBaslat();
    }

    void HandleElBasladi(int bahis) => KAYIT_SIRALAMA.Ekle(0, bahis, DateTime.UtcNow);

    void HandleElBitti(EL_SONUCU sonuc)
    {
        if (sonuc.kazanc > 0) KAYIT_SIRALAMA.Ekle(sonuc.kazanc, 0, DateTime.UtcNow);
    }

    async void GonderBaslat()
    {
        try { await Gonder(); }
        catch (Exception e) { Debug.LogException(e); }
    }

    // Sıralama penceresi de açılırken çağırır: oyuncu son elini tabloda görsün.
    // Gönderim sürerken çağrılırsa bitince bir tur daha döner: o sırada seçilen ad / oynanan el 5 dk beklemesin.
    public Task Gonder()
    {
        _sonGonderim = Time.unscaledTime;
        if (Application.internetReachability == NetworkReachability.NotReachable) return Task.CompletedTask;
        if (_gonderim != null && !_gonderim.IsCompleted) { _tekrar = true; return _gonderim; }
        return _gonderim = GonderIc();
    }

    async Task GonderIc()
    {
        do
        {
            _tekrar = false;
            foreach (var tur in DONEM.Hepsi)
            {
                foreach (bool onceki in new[] { true, false })
                {
                    var s = KAYIT_SIRALAMA.GetBekleyen(tur, onceki, DateTime.UtcNow);
                    if (s == null) continue;
                    string ad = KAYIT_SIRALAMA.GetAd();
                    var sonuc = await _servis.Gonder(s.Value, ad, Ulke());
                    if (sonuc == GONDERIM_SONUCU.Ulasilamadi) return;
                    if (sonuc == GONDERIM_SONUCU.Tamam) KAYIT_SIRALAMA.Gonderildi(tur, s.Value, ad);
                    else if (onceki) KAYIT_SIRALAMA.OncekiniBirak(tur);
                }
            }
        }
        while (_tekrar);
    }

    static string _ulke;

    public static string Ulke()
    {
        if (_ulke != null) return _ulke;
        string u = "";
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (var sinif = new AndroidJavaClass("java.util.Locale"))
            using (var yerel = sinif.CallStatic<AndroidJavaObject>("getDefault"))
                u = yerel.Call<string>("getCountry");
        }
        catch (Exception e) { Debug.LogWarning("Siralama: ulke okunamadi - " + e.Message); }
#endif
        u = (u ?? "").ToUpperInvariant();
        bool gecerli = u.Length == 2 && u[0] >= 'A' && u[0] <= 'Z' && u[1] >= 'A' && u[1] <= 'Z';
        return _ulke = gecerli ? u : "XX";
    }
}

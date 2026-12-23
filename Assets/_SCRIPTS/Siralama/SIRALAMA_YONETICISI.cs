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
    bool  _gonderiyor;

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
    public async Task Gonder()
    {
        _sonGonderim = Time.unscaledTime;
        if (_gonderiyor || Application.internetReachability == NetworkReachability.NotReachable) return;
        _gonderiyor = true;
        try
        {
            foreach (var tur in DONEM.Hepsi)
            {
                foreach (bool onceki in new[] { true, false })
                {
                    var s = KAYIT_SIRALAMA.GetBekleyen(tur, onceki, DateTime.UtcNow);
                    if (s == null) continue;
                    var sonuc = await _servis.Gonder(s.Value, KAYIT_SIRALAMA.GetAd(), Ulke());
                    if (sonuc == GONDERIM_SONUCU.Ulasilamadi) return;
                    if (sonuc == GONDERIM_SONUCU.Tamam) KAYIT_SIRALAMA.Gonderildi(tur, s.Value);
                    else if (onceki) KAYIT_SIRALAMA.OncekiniBirak(tur);
                }
            }
        }
        finally { _gonderiyor = false; }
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

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Sıralama penceresi: Kazanç/Bahis · Dünya/Ülke · Hafta/Ay/Yıl. Sunucuyu tanımaz, yalnız ISiralamaServisi'ni bilir.
public class UI_SIRALAMA : MonoBehaviour
{
    const int   SATIR_SAYISI  = 20;
    const float ONBELLEK_SN   = 120f;   // aynı sekmeye dönünce yeniden okuma yok (günlük okuma kotası)
    const int   GONDERIM_BEKLE_MS = 5000;

    [SerializeField] Button _btnKazanc, _btnBahis, _btnDunya, _btnUlke, _btnHafta, _btnAy, _btnYil, _btnClose, _btnAd;
    [SerializeField] UI_AD     _adPenceresi;
    [SerializeField] UI_OYUNCU _oyuncuPenceresi;
    [SerializeField] UI_SIRALAMA_SATIRI _satirPrefab, _benimSatir;
    [SerializeField] Transform  _icerik;
    [SerializeField] ScrollRect _scroll;
    [SerializeField] TMP_Text   _txtDurum, _txtKalan;

    static readonly Color _seciliZemin = new Color32(255, 204, 0, 255), _zemin = new Color32(0, 5, 100, 255);
    static readonly Color _seciliYazi  = new Color32(200, 0, 16, 255),  _yazi  = new Color32(252, 255, 0, 255);   // ödeme tablosunun sarısı
    static readonly Dictionary<string, KeyValuePair<float, SIRALAMA_SONUCU>> _onbellek = new Dictionary<string, KeyValuePair<float, SIRALAMA_SONUCU>>();

    SIRALAMA_TURU _tur   = SIRALAMA_TURU.Kazanc;
    DONEM_TURU    _donem = DONEM_TURU.Hafta;
    bool _ulkem;
    int  _istek;   // yalnız en son istenen sekmenin cevabı ekrana yazılır

    void Awake()
    {
        var canvas = GetComponent<Canvas>();
        if (canvas != null) canvas.sortingOrder = 20;
    }

    void Start()
    {
        _btnKazanc.onClick.AddListener(() => Sec(() => _tur = SIRALAMA_TURU.Kazanc));
        _btnBahis .onClick.AddListener(() => Sec(() => _tur = SIRALAMA_TURU.Bahis));
        _btnDunya .onClick.AddListener(() => Sec(() => _ulkem = false));
        _btnUlke  .onClick.AddListener(() => Sec(() => _ulkem = true));
        _btnHafta .onClick.AddListener(() => Sec(() => _donem = DONEM_TURU.Hafta));
        _btnAy    .onClick.AddListener(() => Sec(() => _donem = DONEM_TURU.Ay));
        _btnYil   .onClick.AddListener(() => Sec(() => _donem = DONEM_TURU.Yil));
        _btnClose .onClick.AddListener(HandleClose);
        _btnAd    .onClick.AddListener(HandleAd);

        string ulke = SIRALAMA_YONETICISI.Ulke();
        _btnUlke.gameObject.SetActive(ulke != "XX");
        Goster(true);

        if (SIRALAMA_YONETICISI.instance != null && KAYIT_SIRALAMA.AdSorulsun())
        {
            KAYIT_SIRALAMA.SetAdSoruldu();
            AdPenceresiAc();
        }
    }

    void Sec(Action degistir)
    {
        TusSesi();
        degistir();
        Goster(false);
    }

    async void Goster(bool onceGonder)
    {
        try { await GosterIc(onceGonder); }
        catch (Exception e) { Debug.LogException(e); if (this != null) Durum("NOT AVAILABLE"); }
    }

    async Task GosterIc(bool onceGonder)
    {
        int istek = ++_istek;
        DateTime simdi = DateTime.UtcNow;
        var    benim = KAYIT_SIRALAMA.GetSimdiki(_donem, simdi);
        long   puan  = _tur == SIRALAMA_TURU.Kazanc ? benim.kazanc : benim.bahis;
        string ulke  = _ulkem ? SIRALAMA_YONETICISI.Ulke() : null;
        string anahtar = benim.donem + _tur + ulke;
        var    tur   = _tur;

        SekmeleriBoya();
        _txtKalan.text = Kalan(DONEM.Bitis(_donem, simdi) - simdi);
        BenimSatir(0, puan);
        Temizle();

        var yonetici = SIRALAMA_YONETICISI.instance;
        if (yonetici == null) { Durum("NOT AVAILABLE"); return; }

        KeyValuePair<float, SIRALAMA_SONUCU> eski;
        SIRALAMA_SONUCU sonuc = null;
        if (!onceGonder && _onbellek.TryGetValue(anahtar, out eski) && Time.unscaledTime - eski.Key < ONBELLEK_SN) sonuc = eski.Value;

        if (sonuc == null)
        {
            Durum("LOADING...");
            // Son el tabloda görünsün; bağlantı kötüyse pencereyi bekletme.
            if (onceGonder) await Task.WhenAny(yonetici.Gonder(), Task.Delay(GONDERIM_BEKLE_MS));
            sonuc = await yonetici.Servis.Getir(benim.donem, tur, ulke, SATIR_SAYISI, puan);
            if (sonuc != null) _onbellek[anahtar] = new KeyValuePair<float, SIRALAMA_SONUCU>(Time.unscaledTime, sonuc);
        }

        if (this == null || istek != _istek) return;   // pencere kapandı ya da başka sekme seçildi
        if (sonuc == null) { Durum("NO CONNECTION"); return; }

        Durum(sonuc.satirlar.Count == 0 ? "NO SCORES YET" : "");
        for (int i = 0; i < sonuc.satirlar.Count; i++)
        {
            var s = sonuc.satirlar[i];
            int sira = i + 1;
            var satir = Instantiate(_satirPrefab, _icerik);
            satir.Ata(sira, s);
            if (!s.ben) satir.SetTikla(() => HandleOyuncu(s, benim.donem, () => { if (satir != null) satir.Ata(sira, s); }));
        }
        _scroll.verticalNormalizedPosition = 1f;
        BenimSatir(sonuc.benimSiram, puan);
    }

    void BenimSatir(long sira, long puan)
    {
        _benimSatir.Ata(sira, new SIRALAMA_SATIRI { ad = "YOU: " + KAYIT_SIRALAMA.GetAd(), ulke = SIRALAMA_YONETICISI.Ulke(), puan = puan, ben = true });
    }

    void SekmeleriBoya()
    {
        Boya(_btnKazanc, _tur == SIRALAMA_TURU.Kazanc);
        Boya(_btnBahis,  _tur == SIRALAMA_TURU.Bahis);
        Boya(_btnDunya,  !_ulkem);
        Boya(_btnUlke,   _ulkem);
        Boya(_btnHafta,  _donem == DONEM_TURU.Hafta);
        Boya(_btnAy,     _donem == DONEM_TURU.Ay);
        Boya(_btnYil,    _donem == DONEM_TURU.Yil);
    }

    static void Boya(Button b, bool secili)
    {
        b.image.color = secili ? _seciliZemin : _zemin;
        b.GetComponentInChildren<TMP_Text>(true).color = secili ? _seciliYazi : _yazi;
    }

    static string Kalan(TimeSpan t) => t.TotalDays >= 1 ? $"{(int)t.TotalDays}D {t.Hours}H LEFT" : $"{t.Hours}H {t.Minutes}M LEFT";

    void Durum(string metin) => _txtDurum.text = metin;

    void Temizle()
    {
        foreach (Transform eski in _icerik) Destroy(eski.gameObject);
    }

    void HandleAd()
    {
        TusSesi();
        AdPenceresiAc();
    }

    void AdPenceresiAc()
    {
        Instantiate(_adPenceresi).Degisti = () =>
        {
            _onbellek.Clear();
            if (this != null) Goster(true);
        };
    }

    void HandleOyuncu(SIRALAMA_SATIRI s, string donem, Action degisti)
    {
        TusSesi();
        var pencere = Instantiate(_oyuncuPenceresi);
        pencere.Ata(s, donem);
        pencere.Degisti = degisti;
    }

    void HandleClose()
    {
        TusSesi();
        Destroy(gameObject);
    }

    static void TusSesi()
    {
        if (SesKutusu.instance != null) SesKutusu.instance.Play(NameOfAudioClip.VideoPokerTusaBas);
    }
}

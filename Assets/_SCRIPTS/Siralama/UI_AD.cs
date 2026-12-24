using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Takma ad penceresi. İlk ad ücretsiz, sonrakiler UCRET kredi. Kurallar kabul edilmeden ad kaydedilmez (Play: kullanıcı içeriği).
public class UI_AD : MonoBehaviour
{
    public const int UCRET = 10000;

    [SerializeField] TMP_InputField _giris;
    [SerializeField] Button   _btnKaydet, _btnKabul, _btnClose;
    [SerializeField] TMP_Text _txtUcret, _txtDurum, _txtKabul, _txtKaydet;

    public Action Degisti;
    bool _kabul, _odemeOnayi;

    void Awake() => GetComponent<Canvas>().sortingOrder = 25;

    void Start()
    {
        _kabul = KAYIT_SIRALAMA.GetSartKabul();
        _giris.characterLimit = TAKMA_AD.EN_COK;
        string oneri = KAYIT_SIRALAMA.GetAdDegisim() == 0 ? PlayAdi() : "";
        _giris.text = oneri != "" ? oneri : KAYIT_SIRALAMA.GetAdDegisim() == 0 ? "" : KAYIT_SIRALAMA.GetAd();
        _giris.onValueChanged.AddListener(HandleYazildi);
        _btnKaydet.onClick.AddListener(HandleKaydet);
        _btnKabul.onClick.AddListener(HandleKabul);
        _btnClose.onClick.AddListener(HandleClose);
        _txtDurum.text = "";
        Yenile();
    }

    void Yenile()
    {
        bool ucretsiz = KAYIT_SIRALAMA.GetAdDegisim() == 0;
        _txtUcret.text  = ucretsiz ? "FIRST NAME IS FREE" : $"COST {Sayi(UCRET)}   YOU HAVE {Sayi(KAYIT.GetAnaBakiye())}";
        _txtKabul.text  = _kabul ? "RULES ACCEPTED" : "TAP TO ACCEPT RULES";
        _txtKaydet.text = _odemeOnayi ? $"PAY {Sayi(UCRET)}" : "SAVE";
        _btnKaydet.interactable = _kabul;
    }

    void HandleYazildi(string metin)
    {
        _odemeOnayi = false;
        _txtDurum.text = "";
        Yenile();
    }

    void HandleKabul()
    {
        TusSesi();
        _kabul = !_kabul;
        _odemeOnayi = false;
        Yenile();
    }

    void HandleKaydet()
    {
        TusSesi();
        string ad = TAKMA_AD.Duzelt(_giris.text);
        _giris.SetTextWithoutNotify(ad);

        var sonuc = TAKMA_AD.Denetle(ad, KAYIT_SIRALAMA.GetAd());
        var yonetici = SIRALAMA_YONETICISI.instance;
        if (sonuc == AD_SONUCU.Uygun && yonetici != null && yonetici.Servis.AdYasakli(ad)) sonuc = AD_SONUCU.Uygunsuz;
        if (sonuc != AD_SONUCU.Uygun)
        {
            _odemeOnayi = false;
            _txtDurum.text = sonuc == AD_SONUCU.Kisa ? $"USE {TAKMA_AD.EN_AZ}-{TAKMA_AD.EN_COK} LETTERS A-Z OR NUMBERS"
                           : sonuc == AD_SONUCU.Ayni ? "THIS IS ALREADY YOUR NAME" : "THIS NAME IS NOT ALLOWED";
            Yenile();
            return;
        }

        bool ucretli = KAYIT_SIRALAMA.GetAdDegisim() > 0;
        if (ucretli && KAYIT.GetAnaBakiye() < UCRET) { _txtDurum.text = "NOT ENOUGH CREDITS"; return; }
        if (ucretli && !_odemeOnayi)   // ikinci dokunuş öder: yanlışlıkla 10.000 gitmesin
        {
            _odemeOnayi = true;
            _txtDurum.text = "TAP AGAIN TO CONFIRM";
            Yenile();
            return;
        }

        if (ucretli) KAYIT.AddToAnaBakiye(-UCRET);
        KAYIT_SIRALAMA.SetSartKabul();
        KAYIT_SIRALAMA.SetAd(ad);
        PlayerPrefs.Save();
        var oyun = GameManagerVideoPoker.instance;
        if (ucretli && oyun != null)
        {
            oyun.WriteCreditAndBet();
            if (!oyun.isAdim2) oyun.CheckBetAndCredit();
        }
        Degisti?.Invoke();
        Destroy(gameObject);
    }

    // Play Games'e girilmişse oradaki ad yalnız ÖNERİ olarak kutuya gelir; oyuncu kaydetmeden hiçbir yere gitmez.
    static string PlayAdi()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            var play = GooglePlayGames.PlayGamesPlatform.Instance;
            if (play.IsAuthenticated())
            {
                string ad = TAKMA_AD.Duzelt(play.GetUserDisplayName());
                if (TAKMA_AD.Denetle(ad, "") == AD_SONUCU.Uygun) return ad;
            }
        }
        catch (Exception e) { Debug.LogWarning("Takma ad: Play adi okunamadi - " + e.Message); }
#endif
        return "";
    }

    static string Sayi(int v) => v.ToString("N0", CultureInfo.InvariantCulture);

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

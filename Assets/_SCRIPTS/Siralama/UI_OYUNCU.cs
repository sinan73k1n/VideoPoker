using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Listede bir ada dokununca açılır: şikâyet et (sunucuya tek satır) / engelle (yalnız bu telefonda gizler).
public class UI_OYUNCU : MonoBehaviour
{
    [SerializeField] Button   _btnSikayet, _btnEngelle, _btnClose;
    [SerializeField] TMP_Text _txtAd, _txtDurum, _txtEngelle;

    public Action Degisti;
    SIRALAMA_SATIRI _satir;
    string _donem;

    public void Ata(SIRALAMA_SATIRI satir, string donem)
    {
        _satir = satir;
        _donem = donem;
    }

    void Awake() => GetComponent<Canvas>().sortingOrder = 25;

    void Start()
    {
        _btnSikayet.onClick.AddListener(HandleSikayet);
        _btnEngelle.onClick.AddListener(HandleEngelle);
        _btnClose.onClick.AddListener(HandleClose);
        _txtDurum.text = "REPORT A BAD NAME, OR BLOCK TO HIDE IT ON THIS DEVICE";
        _btnSikayet.interactable = !_satir.gizli;
        Yenile();
    }

    void Yenile()
    {
        bool engelli = KAYIT_SIRALAMA.Engelli(_satir.id);
        _txtAd.text = engelli ? "BLOCKED" : _satir.ad;
        _txtEngelle.text = engelli ? "UNBLOCK" : "BLOCK";
    }

    async void HandleSikayet()
    {
        TusSesi();
        _btnSikayet.interactable = false;
        _txtDurum.text = "SENDING...";
        bool gitti = false;
        try
        {
            var yonetici = SIRALAMA_YONETICISI.instance;
            if (yonetici != null)
            {
                var is_ = yonetici.Servis.SikayetEt(_satir, _donem);
                gitti = await Task.WhenAny(is_, Task.Delay(10000)) == is_ && await is_;
            }
        }
        catch (Exception e) { Debug.LogException(e); }
        if (this == null) return;
        _txtDurum.text = gitti ? "THANK YOU. WE WILL REVIEW THIS NAME" : "NOT SENT. TRY AGAIN LATER";
        _btnSikayet.interactable = !gitti;
    }

    void HandleEngelle()
    {
        TusSesi();
        KAYIT_SIRALAMA.SetEngelli(_satir.id, !KAYIT_SIRALAMA.Engelli(_satir.id));
        Yenile();
        Degisti?.Invoke();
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

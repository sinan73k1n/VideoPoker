using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Sıralama penceresindeki tek satır; alttaki "SEN" satırı da aynı prefabdır.
public class UI_SIRALAMA_SATIRI : MonoBehaviour
{
    [SerializeField] Image    _imgZemin;
    [SerializeField] TMP_Text _txtSira, _txtUlke, _txtAd, _txtPuan;

    static readonly Color _altin = new Color32(255, 204, 0, 255), _gumus = new Color32(214, 222, 235, 255), _bronz = new Color32(222, 142, 74, 255);
    static readonly Color _zemin = new Color32(0, 5, 128, 255), _zeminBen = new Color32(170, 10, 24, 255);

    public void Ata(long sira, SIRALAMA_SATIRI s)
    {
        _txtSira.text  = sira > 0 ? "#" + Sayi(sira) : "-";
        _txtSira.color = s.ben ? Color.white : sira == 1 ? _altin : sira == 2 ? _gumus : sira == 3 ? _bronz : Color.white;
        _txtUlke.text  = s.ulke == "XX" ? "" : s.ulke;
        _txtAd.text    = s.ad;
        _txtPuan.text  = Sayi(s.puan);
        _imgZemin.color = s.ben ? _zeminBen : _zemin;
    }

    static string Sayi(long v) => v.ToString("N0", CultureInfo.InvariantCulture);
}

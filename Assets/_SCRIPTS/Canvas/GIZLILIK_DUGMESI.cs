using UnityEngine;
using UnityEngine.UI;

// Gizlilik politikasını tarayıcıda açar. Play şartı: bağlantı mağazadan başka OYUNUN İÇİNDE de bulunur.
[RequireComponent(typeof(Button))]
public class GIZLILIK_DUGMESI : MonoBehaviour
{
    public const string ADRES = "https://www.s7-software.top/Privacy/VideoPoker";

    void Awake() => GetComponent<Button>().onClick.AddListener(HandleAc);

    void HandleAc()
    {
        if (SesKutusu.instance != null) SesKutusu.instance.Play(NameOfAudioClip.VideoPokerTusaBas);
        Application.OpenURL(ADRES);
    }
}

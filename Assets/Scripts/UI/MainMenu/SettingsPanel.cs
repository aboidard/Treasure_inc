using UnityEngine;
using UnityEngine.UI;

/// <summary>The settings: the nickname of the player, the sounds and the link to its inventory on the web site.</summary>
public class SettingsPanel : Panel
{
    public Text idUtilisateur;
    public static SettingsPanel instance;

    [Header("Sounds")]
    public Button soundButton;

    [Header("Style of the interface: shown when there is a choice")]
    public Button skinButton;

    [Header("Nickname")]
    public GameObject nicknameBox;
    public Text nicknameLabel;
    public Text nickname;
    public Button nicknameButton;
    public Text nicknameLeft;

    [Header("Nickname just drawn: to take or not")]
    public GameObject nicknameDialog;
    public Text dialogTitle;
    public Text dialogNickname;
    public Button takeButton;
    public Button keepButton;
    public Text dialogLeft;

    private Text soundLabel;
    private bool asking;

    void Awake()
    {
        if (instance != null)
        {
            Debug.LogWarning("plus d'une instance de " + this.GetType().Name + " dans la scène");
            return;
        }
        instance = this;
    }

    protected override void WillStart()
    {
        if (soundButton == null)
        {
            // missing in the scene
            soundButton = UIBuilder.Button(UIBuilder.Child("SoundButton", panel.transform, new Vector2(0.25f, 0.67f), new Vector2(0.75f, 0.8f)),
                "", 46, null);
        }
        soundButton.onClick.AddListener(ToggleSound);
        soundLabel = soundButton.GetComponentInChildren<Text>(true);
        UpdateSoundLabel();

        if (skinButton != null)
        {
            skinButton.gameObject.SetActive(UISkins.HasChoice);
            skinButton.onClick.AddListener(ChangeSkin);
            UpdateSkinLabel();
        }

        nicknameLabel.text = L.T("nickname.yours");
        nicknameButton.GetComponentInChildren<Text>(true).text = L.T("nickname.change");
        nicknameButton.onClick.AddListener(() => Ask(NetworkManager.drawNicknameEndPoint, new { }));
        dialogTitle.text = L.T("nickname.new");
        takeButton.GetComponentInChildren<Text>(true).text = L.T("nickname.take");
        takeButton.onClick.AddListener(() => Choose(true));
        keepButton.onClick.AddListener(() => Choose(false));
        nicknameDialog.SetActive(false);
    }

    private void ToggleSound()
    {
        SoundManager.Instance.Muted = !SoundManager.Instance.Muted;
        UpdateSoundLabel();
        // heard at once when the sounds come back
        SoundManager.Play(Sfx.Coins);
    }

    private void ChangeSkin()
    {
        UISkins.ChooseNext();
        UpdateSkinLabel();
        SoundManager.Play(Sfx.Tick);
    }

    private void UpdateSkinLabel()
    {
        skinButton.GetComponentInChildren<Text>(true).text = L.F("settings.skin", L.T(UISkins.Current.nameKey));
    }

    private void UpdateSoundLabel()
    {
        soundLabel.text = SoundManager.Instance.Muted ? L.T("settings.sound_off") : L.T("settings.sound_on");
    }

    protected override void WillShow()
    {
        idUtilisateur.text = NetworkManager.Instance.publicKey;
        RenderNickname();
    }

    public void OnClickSite()
    {
        Application.OpenURL(GameServer.SiteUrl + "/chest?id=" + NetworkManager.Instance.publicKey);
    }

    /// <summary>The nickname just drawn is taken or not: nothing else is an answer.</summary>
    public override bool GoBack() => nicknameDialog.activeInHierarchy;

    // ---- the nickname

    /// <summary>The nickname, and the one just drawn as long as the player did not choose, even after a restart.</summary>
    private void RenderNickname()
    {
        // an older server has no nicknames
        nicknameBox.SetActive(Nickname.Current != null);
        nicknameDialog.SetActive(Nickname.Current != null && Nickname.Proposal != null);
        if (Nickname.Current == null) return;

        int left = Nickname.ChangesLeft;
        string current = Nickname.Display(Nickname.Current);
        nickname.text = current;
        nicknameLeft.text = left > 0 ? L.N("nickname.left", left) : L.T("nickname.left.none");
        nicknameButton.interactable = left > 0;

        dialogNickname.text = Nickname.Display(Nickname.Proposal);
        keepButton.GetComponentInChildren<Text>(true).text = L.F("nickname.keep", current);
        dialogLeft.text = left > 0 ? L.N("nickname.either", left) : L.T("nickname.either.none");
    }

    private void Choose(bool take)
    {
        Ask(NetworkManager.chooseNicknameEndPoint, new { take });
    }

    private void Ask(string endPoint, object body)
    {
        if (asking) return;
        asking = true;
        // not on this panel: closed before the answer, it would never know what the server did
        NetworkManager.Instance.StartCoroutine(NetworkManager.Instance.PostJson(endPoint, body, (status, text) =>
        {
            asking = false;
            if (status == 200)
            {
                bool drawn = Nickname.Proposal == null;
                Nickname.Apply(NicknameAPI.Parse(text));
                RenderNickname();
                SoundManager.Play(drawn ? Sfx.PanelOpen : Sfx.PanelClose);
                return;
            }
            Debug.LogWarning("Nickname request failed (" + status + ") : " + text);
            MessagePanel.instance.DisplayMessage(L.T("error.title"),
                L.T(status == 410 ? "nickname.left.none" : "nickname.error"));
        }));
    }
}

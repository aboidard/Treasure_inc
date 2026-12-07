using UnityEngine;

public class LoadAndSaveData : MonoBehaviour
{
    public static LoadAndSaveData instance;

    void Awake()
    {
        if (instance != null)
        {
            Debug.LogWarning("plus d'une instance de " + this.GetType().Name + " dans la scène");
            return;
        }
        instance = this;
    }

    public void LoadUserKeys()
    {
        NetworkManager.Instance.publicKey = PlayerPrefs.GetString(PlayerProfile.Key("publicKey"));
        NetworkManager.Instance.privateKey = PlayerPrefs.GetString(PlayerProfile.Key("privateKey"));
    }

    public void SaveUserKeys()
    {
        PlayerPrefs.SetString(PlayerProfile.Key("publicKey"), NetworkManager.Instance.publicKey);
        PlayerPrefs.SetString(PlayerProfile.Key("privateKey"), NetworkManager.Instance.privateKey);
        PlayerPrefs.Save();
    }
}

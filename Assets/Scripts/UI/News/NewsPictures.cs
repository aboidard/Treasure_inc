using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// The pictures of the news, downloaded while the window is open and freed when it closes: an "upload:" reference (a
/// picture sent from the administration, served by the API), an https address or the name of a sprite of the game.
/// </summary>
public class NewsPictures
{
    private const int timeout = 20;
    private static readonly Regex upload = new Regex("^upload:([0-9a-f]{32})$");

    /// <summary>Null: being downloaded, or not found.</summary>
    private readonly Dictionary<string, Sprite> found = new Dictionary<string, Sprite>();
    private readonly HashSet<string> loading = new HashSet<string>();
    private readonly List<UnityWebRequest> requests = new List<UnityWebRequest>();
    // what was made here, not the sprites of the game
    private readonly List<UnityEngine.Object> made = new List<UnityEngine.Object>();

    /// <summary>Reads a picture, then calls onDone with it; with null when it cannot be read.</summary>
    public IEnumerator Load(string image, Action<Sprite> onDone)
    {
        image = image?.Trim();
        if (string.IsNullOrEmpty(image))
        {
            onDone(null);
            yield break;
        }
        // the same picture may be asked for twice: the cover, then the article
        while (loading.Contains(image)) yield return null;
        if (!found.TryGetValue(image, out Sprite sprite))
        {
            string url = Url(image);
            if (url == null) sprite = GameSprite(image);
            else
            {
                loading.Add(image);
                yield return Download(url, read => sprite = read);
                loading.Remove(image);
            }
            found[image] = sprite;
        }
        onDone(sprite);
    }

    /// <summary>Frees the pictures downloaded, and stops those on their way. Nothing may show them any more.</summary>
    public void Clear()
    {
        foreach (UnityWebRequest request in requests)
        {
            request.Abort();
            request.Dispose();
        }
        requests.Clear();
        foreach (UnityEngine.Object one in made) UnityEngine.Object.Destroy(one);
        made.Clear();
        found.Clear();
        loading.Clear();
    }

    private static string Url(string image)
    {
        Match sent = upload.Match(image);
        if (sent.Success) return NetworkManager.apiUrl + NetworkManager.newsImageEndPoint + sent.Groups[1].Value;
        return image.StartsWith("https://") ? image : null;
    }

    private IEnumerator Download(string url, Action<Sprite> onDone)
    {
        UnityWebRequest request = UnityWebRequestTexture.GetTexture(url, true);
        request.timeout = timeout;
        requests.Add(request);
        yield return request.SendWebRequest();
        Texture2D texture = request.result == UnityWebRequest.Result.Success ? DownloadHandlerTexture.GetContent(request) : null;
        if (texture == null) Debug.LogWarning("news picture not loaded: " + url + " (" + request.error + ")");
        requests.Remove(request);
        request.Dispose();
        if (texture == null)
        {
            onDone(null);
            yield break;
        }
        texture.wrapMode = TextureWrapMode.Clamp;
        made.Add(texture);
        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        made.Add(sprite);
        onDone(sprite);
    }

    /// <summary>A sprite of Resources/Sprites (or of one of its folders: "Bosses/fulbubulg"); the first one of a sheet.</summary>
    private static Sprite GameSprite(string name)
    {
        Sprite[] sprites = Resources.LoadAll<Sprite>("Sprites/" + name);
        if (sprites.Length > 0) return sprites[0];
        Debug.LogWarning("news picture unknown: " + name);
        return null;
    }
}

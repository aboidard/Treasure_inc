using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The news of the game: the articles published from the administration, in its order. Each one shows its cover, its
/// category, its title and its summary; "En savoir plus" opens the article, with its texts and its pictures.
/// The window opens by itself once after each login, when the main scene is there and the tutorial is over (OnLogin,
/// then OnTutorialOver); not when nothing is published or when the server does not answer. NewsButton opens it again.
/// The window ("NewsWindow", under the canvas of MainScene) and the entry of an article (Assets/Prefabs/UI/NewsEntry)
/// are laid out in the editor; the code fills them.
/// </summary>
public class NewsWindow : Panel
{
    private static NewsWindow instance;
    /// <summary>The player has just logged in: the news are still to be shown.</summary>
    private static bool pending;

    /// <summary>The news are about to open by themselves: another window that does it waits for its turn.</summary>
    public static bool IsExpected { get; private set; }

    private const float entryHeight = 460f;
    private const float maxPictureHeight = 700f;
    // a sprite of the game is small: it is shown at this height
    private const float spriteHeight = 320f;
    private const int bodySize = 40;
    private const int headingSize = 54;
    private const int captionSize = 30;
    private static string BoldColor => UISkin.Hex(UISkins.Current.highlight);

    [SerializeField] private Text title;
    [SerializeField] private Text status;
    /// <summary>The list of the articles.</summary>
    [SerializeField] private ScrollRect listView;
    /// <summary>The article being read.</summary>
    [SerializeField] private ScrollRect articleView;
    [SerializeField] private Button back;
    /// <summary>One article of the list: Frame/Cover, Category (Label), Title, Summary, Date, More (Text).</summary>
    [SerializeField] private GameObject entryPrefab;

    private readonly NewsPictures pictures = new NewsPictures();

    private void Awake()
    {
        instance = this;
    }

    // ---- opening

    /// <summary>The player is logged in: the news will be shown once the tutorial is known to be over.</summary>
    public static void OnLogin()
    {
        pending = true;
    }

    /// <summary>The tutorial is over, long ago or just now: shows the news if they were not since the login.</summary>
    public static void OnTutorialOver()
    {
        IsExpected = false;
        if (!pending || Navigation.instance == null) return;
        pending = false;
        IsExpected = true;
        Navigation.instance.StartCoroutine(OpenAlone());
    }

    /// <summary>Reads the news, then shows them when the player has nothing else open; silent when there are none.</summary>
    private static IEnumerator OpenAlone()
    {
        List<NewsArticleAPI> news = null;
        yield return Read(read => news = read);
        if (news == null || news.Count == 0)
        {
            IsExpected = false;
            yield break;
        }
        // a screen that closes to open another one must not let the news in between
        float free = 0f;
        while (free < 0.5f)
        {
            free = Navigation.IsBusy ? 0f : free + Time.unscaledDeltaTime;
            yield return null;
        }
        IsExpected = false;
        instance.Show();
        instance.StopAllCoroutines();
        instance.status.text = "";
        instance.Fill(news);
    }

    /// <summary>The button of the news.</summary>
    public static void Toggle()
    {
        instance.Show();
    }

    protected override void WillStart()
    {
        back.onClick.AddListener(ShowList);
        Label(back).text = L.T("news.back");
        title.text = L.T("news.title");
    }

    /// <summary>Reads the news again and shows them, or tells that there are none.</summary>
    protected override void WillShow()
    {
        StopAllCoroutines();
        pictures.Clear();
        ShowList();
        Clear(listView);
        StartCoroutine(Load());
    }

    /// <summary>From an article to the list.</summary>
    public override bool GoBack()
    {
        if (!articleView.gameObject.activeSelf) return false;
        ShowList();
        return true;
    }

    private void OnDisable()
    {
        // the scene is left
        pictures.Clear();
    }

    // ---- the list

    /// <summary>Reads the published articles; null when the server failed, or does not know the news yet.</summary>
    private static IEnumerator Read(Action<List<NewsArticleAPI>> onDone)
    {
        List<NewsArticleAPI> news = null;
        yield return NetworkManager.Instance.GetJson(NetworkManager.newsEndPoint, (code, text) =>
        {
            if (code != 200) return;
            try
            {
                news = JsonConvert.DeserializeObject<NewsAPI>(text)?.news;
            }
            catch (JsonException e)
            {
                Debug.LogWarning("Unreadable news: " + e.Message);
            }
        });
        onDone(news);
    }

    private IEnumerator Load()
    {
        status.text = L.T("common.loading");
        List<NewsArticleAPI> news = null;
        yield return Read(read => news = read);
        status.text = news == null ? L.T("news.error.load") : news.Count == 0 ? L.T("news.none") : "";
        if (news != null) Fill(news);
    }

    private void Fill(List<NewsArticleAPI> news)
    {
        foreach (NewsArticleAPI article in news) Add(article);
        listView.verticalNormalizedPosition = 1f;
    }

    private void Add(NewsArticleAPI article)
    {
        Transform entry = entryPrefab != null ? Instantiate(entryPrefab, listView.content).transform : BuildEntry(listView.content);
        entry.name = "News_" + article.code;

        // the icon of the news stays when there is no cover
        Image cover = Part<Image>(entry, "Frame/Cover");
        StartCoroutine(pictures.Load(article.image, sprite =>
        {
            if (sprite == null || cover == null) return;
            cover.sprite = sprite;
            cover.color = Color.white;
        }));
        Part<Image>(entry, "Category").color = CategoryColor(article.category);
        Part<Text>(entry, "Category/Label").text = L.T("news.category." + article.category, L.T("news.category.update"));
        Plain(Part<Text>(entry, "Title")).text = NewsContent.Glue(article.DisplayTitle);
        Plain(Part<Text>(entry, "Summary")).text = NewsContent.Glue(article.DisplaySummary);
        Part<Text>(entry, "Date").text = Date(article.publishedAt);
        Button more = Part<Button>(entry, "More");
        Label(more).text = L.T("news.more");
        more.onClick.AddListener(() => ShowArticle(article));
    }

    private static T Part<T>(Transform entry, string path) where T : Component
    {
        return UIBuilder.Find(entry, path).GetComponent<T>();
    }

    private static Text Label(Button button)
    {
        return button.GetComponentInChildren<Text>(true);
    }

    /// <summary>What comes from the administration is never read as rich text.</summary>
    private static Text Plain(Text text)
    {
        text.supportRichText = false;
        return text;
    }

    private static Color CategoryColor(string category)
    {
        switch (category)
        {
            case "event": return new Color32(0xC0, 0x36, 0x36, 0xFF);
            case "tip": return new Color32(0x7A, 0x3F, 0xB5, 0xFF);
            default: return new Color32(0x2E, 0x8B, 0x45, 0xFF);
        }
    }

    private static string Date(string iso)
    {
        return DateTime.TryParse(iso, null, System.Globalization.DateTimeStyles.RoundtripKind, out DateTime date)
            ? date.ToLocalTime().ToString("d", L.Culture) : "";
    }

    private static void Clear(ScrollRect view)
    {
        for (int i = view.content.childCount - 1; i >= 0; i--) Destroy(view.content.GetChild(i).gameObject);
    }

    // ---- an article

    private void ShowList()
    {
        listView.gameObject.SetActive(true);
        articleView.gameObject.SetActive(false);
        back.gameObject.SetActive(false);
        Clear(articleView);
    }

    private void ShowArticle(NewsArticleAPI article)
    {
        Clear(articleView);
        listView.gameObject.SetActive(false);
        articleView.gameObject.SetActive(true);
        back.gameObject.SetActive(true);

        Text heading = Plain(Line("Title", articleView.content, NewsContent.Glue(article.DisplayTitle), headingSize + 10));
        foreach (NewsContent.Block block in NewsContent.Parse(article.DisplayBody)) AddBlock(block);
        // under the last line, so that it does not touch the edge
        UIBuilder.Child("End", articleView.content, Vector2.zero, Vector2.one).gameObject.AddComponent<LayoutElement>().preferredHeight = 20f;
        articleView.StopMovement();
        LayoutRebuilder.ForceRebuildLayoutImmediate(articleView.content);
        articleView.verticalNormalizedPosition = 1f;
    }

    private void AddBlock(NewsContent.Block block)
    {
        switch (block.type)
        {
            case NewsContent.BlockType.Heading:
                SkinText.Set(Line("Heading", articleView.content, NewsContent.Rich(block.text, BoldColor), headingSize), SkinColor.Highlight);
                break;
            case NewsContent.BlockType.Bullet:
                AddBullet(block.text);
                break;
            case NewsContent.BlockType.Image:
                AddPicture(block);
                break;
            default:
                Line("Text", articleView.content, NewsContent.Rich(block.text, BoldColor), bodySize);
                break;
        }
    }

    /// <summary>A text as wide as its parent and as high as it needs.</summary>
    private static Text Line(string name, Transform parent, string content, int size)
    {
        Text text = UIBuilder.Text(UIBuilder.Child(name, parent, new Vector2(0f, 1f), new Vector2(1f, 1f)),
            UIBuilder.ModelText, content, size, TextAnchor.UpperLeft);
        text.resizeTextForBestFit = false;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    private void AddBullet(string content)
    {
        RectTransform row = UIBuilder.Child("Bullet", articleView.content, new Vector2(0f, 1f), new Vector2(1f, 1f));
        HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        LayoutElement dot = Line("Dot", row, "•", bodySize).gameObject.AddComponent<LayoutElement>();
        dot.minWidth = 44f;
        dot.preferredWidth = 44f;
        LayoutElement text = Line("Text", row, NewsContent.Rich(content, BoldColor), bodySize).gameObject.AddComponent<LayoutElement>();
        text.preferredWidth = 0f;
        text.flexibleWidth = 1f;
    }

    /// <summary>A picture and its caption: hidden until it is there, so that a missing one leaves no hole.</summary>
    private void AddPicture(NewsContent.Block block)
    {
        RectTransform holder = UIBuilder.Child("Picture", articleView.content, new Vector2(0f, 1f), new Vector2(1f, 1f));
        LayoutElement size = holder.gameObject.AddComponent<LayoutElement>();
        Image image = UIBuilder.Image(UIBuilder.Child("Image", holder, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero),
            null, Color.white, false);
        image.preserveAspect = true;
        holder.gameObject.SetActive(false);
        Text caption = null;
        if (!string.IsNullOrEmpty(block.text))
        {
            caption = Plain(Line("Caption", articleView.content, block.text, captionSize));
            caption.alignment = TextAnchor.UpperCenter;
            SkinText.Set(caption, SkinColor.TextSecondary);
            caption.gameObject.SetActive(false);
        }
        StartCoroutine(pictures.Load(block.image, sprite =>
        {
            // the article may have been left meanwhile
            if (sprite == null || holder == null) return;
            Vector2 shown = PictureSize(sprite, articleView.viewport.rect.width - 40f, !block.image.Contains(":"));
            image.sprite = sprite;
            image.rectTransform.sizeDelta = shown;
            size.preferredHeight = shown.y;
            size.minHeight = shown.y;
            holder.gameObject.SetActive(true);
            if (caption != null) caption.gameObject.SetActive(true);
        }));
    }

    /// <summary>The size a picture is shown at: its own, reduced to the width of the window, its proportions kept.</summary>
    private static Vector2 PictureSize(Sprite sprite, float width, bool ofTheGame)
    {
        Vector2 size = sprite.rect.size;
        if (ofTheGame) size *= spriteHeight / size.y;
        return size * Mathf.Min(1f, width / size.x, maxPictureHeight / size.y);
    }

    // ---- without the prefab of an entry

    private static Transform BuildEntry(Transform parent)
    {
        Text model = UIBuilder.ModelText;
        RectTransform entry = UIBuilder.Child("NewsEntry", parent, new Vector2(0f, 1f), new Vector2(1f, 1f));
        entry.sizeDelta = new Vector2(0f, entryHeight);
        LayoutElement size = entry.gameObject.AddComponent<LayoutElement>();
        size.minHeight = entryHeight;
        size.preferredHeight = entryHeight;
        UIBuilder.Skinned(entry, SkinSprite.Row, false);

        RectTransform frame = UIBuilder.Child("Frame", entry, new Vector2(0.03f, 0.08f), new Vector2(0.35f, 0.92f));
        UIBuilder.Image(frame, null, new Color(0f, 0f, 0f, 0.25f), false);
        Image cover = UIBuilder.Image(UIBuilder.Child("Cover", frame, new Vector2(0.03f, 0.03f), new Vector2(0.97f, 0.97f)),
            Resources.Load<Sprite>("Sprites/news"), new Color(1f, 1f, 1f, 0.6f), false);
        cover.preserveAspect = true;

        RectTransform category = UIBuilder.Child("Category", entry, new Vector2(0.38f, 0.81f), new Vector2(0.65f, 0.92f));
        UIBuilder.Image(category, null, Color.gray, false);
        UIBuilder.Text(UIBuilder.Child("Label", category, new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.92f)),
            model, "Mise à jour", 30, TextAnchor.MiddleCenter).color = Color.white;
        UIBuilder.Text(UIBuilder.Child("Date", entry, new Vector2(0.67f, 0.81f), new Vector2(0.97f, 0.92f)),
            model, "25/12/2026", 28, TextAnchor.MiddleRight);
        UIBuilder.Text(UIBuilder.Child("Title", entry, new Vector2(0.38f, 0.56f), new Vector2(0.97f, 0.79f)),
            model, "Titre de l'article", 46, TextAnchor.MiddleLeft);
        UIBuilder.Text(UIBuilder.Child("Summary", entry, new Vector2(0.38f, 0.27f), new Vector2(0.97f, 0.55f)),
            model, "Résumé de l'article, sur quelques lignes.", 32, TextAnchor.UpperLeft);
        UIBuilder.Button(UIBuilder.Child("More", entry, new Vector2(0.55f, 0.07f), new Vector2(0.97f, 0.24f)),
            "En savoir plus", 38, () => { });
        return entry;
    }
}

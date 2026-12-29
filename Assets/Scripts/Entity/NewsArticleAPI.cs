using System.Collections.Generic;

/// <summary>An article of the news, published from the administration (GET /V1/news).</summary>
public class NewsArticleAPI
{
    public string code { get; set; }
    /// <summary>"update", "event" or "tip".</summary>
    public string category { get; set; }
    public string title { get; set; }
    public string titleEn { get; set; }
    public string titlePt { get; set; }
    public string summary { get; set; }
    public string summaryEn { get; set; }
    public string summaryPt { get; set; }
    /// <summary>The cover: "upload:" and the id of a picture of the server, an https address or the name of a sprite.</summary>
    public string image { get; set; }
    /// <summary>The content, written as NewsContent reads it.</summary>
    public string body { get; set; }
    public string bodyEn { get; set; }
    public string bodyPt { get; set; }
    /// <summary>ISO-8601.</summary>
    public string publishedAt { get; set; }

    /// <summary>The texts in the language of the game; see L.Admin when one is missing.</summary>
    public string DisplayTitle => L.Admin(title, titleEn, titlePt) ?? "";
    public string DisplaySummary => L.Admin(summary, summaryEn, summaryPt) ?? "";
    public string DisplayBody => L.Admin(body, bodyEn, bodyPt) ?? "";
}

/// <summary>The published articles, in the order chosen in the administration.</summary>
public class NewsAPI
{
    public List<NewsArticleAPI> news { get; set; }
}

using System.Collections.Generic;
using System.Text.RegularExpressions;

/// <summary>
/// The content of an article of the news: a small subset of Markdown, read the same way by the preview of the
/// administration (app/utils/newsContent.js of TreasureIncWeb). Line by line:
///   ## text              a heading
///   - text               a bullet
///   ![caption](image)    a picture, alone on its line
///   (empty line)         ends the paragraph
///   anything else        a line of the paragraph
/// and **text** is bold inside a line. All the rest is plain text.
/// </summary>
public static class NewsContent
{
    public enum BlockType { Text, Heading, Bullet, Image }

    public class Block
    {
        public BlockType type;
        /// <summary>The text, or the caption of a picture.</summary>
        public string text;
        public string image;
    }

    private static readonly Regex imageLine = new Regex(@"^!\[([^\]]*)\]\(([^()\s][^()]*)\)$");
    private static readonly Regex bold = new Regex(@"\*\*([^\n]+?)\*\*");
    // what the rich text of Unity could take for a tag
    private static readonly Regex tag = new Regex(@"<(?=[a-zA-Z/])");
    private static readonly Regex punctuation = new Regex(@" (?=(\*\*)?[:;!?%»])|(?<=«) ");

    public static List<Block> Parse(string body)
    {
        List<Block> blocks = new List<Block>();
        List<string> paragraph = new List<string>();
        void Add(BlockType type, string text, string image = null)
        {
            if (paragraph.Count > 0)
            {
                string lines = string.Join("\n", paragraph);
                paragraph.Clear();
                blocks.Add(new Block { type = BlockType.Text, text = lines });
            }
            if (text != null) blocks.Add(new Block { type = type, text = text, image = image });
        }

        foreach (string raw in (body ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
        {
            string line = raw.Trim();
            Match picture = imageLine.Match(line);
            if (line.Length == 0) Add(BlockType.Text, null);
            else if (picture.Success) Add(BlockType.Image, picture.Groups[1].Value.Trim(), picture.Groups[2].Value.Trim());
            else if (line.StartsWith("## ")) Add(BlockType.Heading, line.Substring(3).Trim());
            else if (line.StartsWith("- ")) Add(BlockType.Bullet, line.Substring(2).Trim());
            else paragraph.Add(line);
        }
        Add(BlockType.Text, null);
        return blocks;
    }

    /// <summary>
    /// The rich text of a line: only the bold of the article is styled. A tag written in the article ("&lt;size=200&gt;")
    /// stays plain text: an empty tag after its "&lt;" keeps Unity from reading it.
    /// </summary>
    public static string Rich(string text, string boldColor) =>
        bold.Replace(tag.Replace(Glue(text), "<<b></b>"), "<b><color=" + boldColor + ">$1</color></b>");

    /// <summary>The punctuation of French stays with its word: no line begins with ":" or "!".</summary>
    public static string Glue(string text) => punctuation.Replace(text ?? "", "\u00A0");
}

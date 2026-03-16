namespace MauiKanataNime.Models;

public class AnimeItem
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Thumbnail { get; set; } = string.Empty;
    public string Episode { get; set; } = string.Empty;
    public string Rating { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty; 
    public string Status { get; set; } = string.Empty;
    public DateTime? DateCreated { get; set; } = DateTime.Now;
}

public class HomeData
{
    public List<AnimeItem> LatestEpisodes { get; set; } = new();
    public List<AnimeItem> Trending { get; set; } = new();
    public List<AnimeItem> NewSeries { get; set; } = new();
    public List<AnimeItem> LatestBatch { get; set; } = new();
}

public class AnimeDetailModel
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Thumbnail { get; set; } = string.Empty;
    public string Synopsis { get; set; } = string.Empty;
    public string JapaneseTitle { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string TotalEpisodes { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Duration { get; set; } = string.Empty;
    public string ReleaseDate { get; set; } = string.Empty;
    public string Rating { get; set; } = string.Empty;
    public string Studio { get; set; } = string.Empty;
    public List<string> Genres { get; set; } = new();
    public List<EpisodeItem> Episodes { get; set; } = new();
    public List<AnimeItem> Recommendations { get; set; } = new();
}

public class EpisodeItem
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Number { get; set; } = string.Empty;
    public string Date { get; set; } = string.Empty;
}

public class WatchData
{
    public string Title { get; set; } = string.Empty;
    public string SeriesSlug { get; set; } = string.Empty;
    public List<StreamItem> Streams { get; set; } = new();
}

public class StreamItem
{
    public string Id { get; set; } = string.Empty;
    public string Quality { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
}

public class ScheduleGroup
{
    public string Day { get; set; } = string.Empty;
    public List<AnimeItem> AnimeList { get; set; } = new();
}

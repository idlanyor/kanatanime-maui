using AngleSharp;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using MauiKanataNime.Models;

namespace MauiKanataNime.Services;

public class AnimeService
{
    private readonly string _baseUrl = "https://v6.animekompi.fun";
    private readonly IBrowsingContext _context;

    public AnimeService()
    {
        var config = Configuration.Default.WithDefaultLoader();
        _context = BrowsingContext.New(config);
    }

    private string CleanTitle(string title)
    {
        if (string.IsNullOrEmpty(title)) return string.Empty;
        return title.Replace("\t", " ").Replace("\n", " ").Replace("\r", " ").Trim();
    }

    private string GetThumbnail(AngleSharp.Dom.IElement el)
    {
        var img = el.QuerySelector("img");
        if (img == null) return string.Empty;

        return img.GetAttribute("data-lazy-src") ?? 
               img.GetAttribute("data-src") ?? 
               img.GetAttribute("src") ?? string.Empty;
    }

    public async Task<HomeData> ScrapeHomeAsync()
    {
        try
        {
            var document = await _context.OpenAsync(_baseUrl);
            var result = new HomeData();

            // 1. Latest Episodes
            var latestNodes = document.QuerySelectorAll(".listupd.normal .bs");
            foreach (var el in latestNodes)
            {
                var url = el.QuerySelector("a")?.GetAttribute("href") ?? "";
                result.LatestEpisodes.Add(new AnimeItem {
                    Id = url.Trim('/').Split('/').LastOrDefault() ?? "",
                    Title = CleanTitle(el.QuerySelector(".tt h2")?.TextContent ?? ""),
                    Thumbnail = GetThumbnail(el),
                    Episode = el.QuerySelector(".epx")?.TextContent.Trim().Replace("Ep ", "").Replace("Episode ", "") ?? "",
                    Type = "episode"
                });
            }

            // 2. Top 10 Trending
            var hothome = document.QuerySelector("#hothome");
            if (hothome != null)
            {
                var current = hothome.NextElementSibling;
                while (current != null && !current.ClassList.Contains("listupd"))
                {
                    current = current.NextElementSibling;
                }

                var trendingNodes = current?.QuerySelectorAll(".bs");
                if (trendingNodes != null)
                {
                    foreach (var el in trendingNodes)
                    {
                        var url = el.QuerySelector("a")?.GetAttribute("href") ?? "";
                        result.Trending.Add(new AnimeItem {
                            Id = url.Trim('/').Split('/').LastOrDefault() ?? "",
                            Title = CleanTitle(el.QuerySelector(".tt")?.TextContent ?? ""),
                            Thumbnail = GetThumbnail(el),
                            Rating = el.QuerySelector(".numscore")?.TextContent.Trim() ?? "0",
                            Type = "anime"
                        });
                    }
                }
            }

            // 3. New Series & 4. Batch
            var bixboxes = document.QuerySelectorAll(".bixbox");
            foreach (var box in bixboxes)
            {
                var header = box.QuerySelector(".releases h3")?.TextContent ?? "";
                if (header.Contains("New Series", StringComparison.OrdinalIgnoreCase))
                {
                    foreach (var el in box.QuerySelectorAll(".bs"))
                    {
                        var url = el.QuerySelector("a")?.GetAttribute("href") ?? "";
                        result.NewSeries.Add(new AnimeItem {
                            Id = url.Trim('/').Split('/').LastOrDefault() ?? "",
                            Title = CleanTitle(el.QuerySelector(".tt")?.TextContent ?? ""),
                            Thumbnail = GetThumbnail(el),
                            Type = "anime"
                        });
                    }
                }
                else if (header.Contains("BATCH", StringComparison.OrdinalIgnoreCase))
                {
                    foreach (var el in box.QuerySelectorAll(".bs"))
                    {
                        var url = el.QuerySelector("a")?.GetAttribute("href") ?? "";
                        result.LatestBatch.Add(new AnimeItem {
                            Id = url.Trim('/').Split('/').LastOrDefault() ?? "",
                            Title = CleanTitle(el.QuerySelector(".tt")?.TextContent ?? ""),
                            Thumbnail = GetThumbnail(el),
                            Type = "batch"
                        });
                    }
                }
            }

            if (!result.NewSeries.Any())
            {
                var movieDoc = await _context.OpenAsync($"{_baseUrl}/movie/");
                var movieNodes = movieDoc.QuerySelectorAll(".listupd .bs").Take(10);
                foreach (var el in movieNodes)
                {
                    var url = el.QuerySelector("a")?.GetAttribute("href") ?? "";
                    result.NewSeries.Add(new AnimeItem {
                        Id = url.Trim('/').Split('/').LastOrDefault() ?? "",
                        Title = CleanTitle(el.QuerySelector(".tt")?.TextContent ?? ""),
                        Thumbnail = GetThumbnail(el),
                        Type = "movie"
                    });
                }
            }

            return result;
        }
        catch (Exception) { return new HomeData(); }
    }

    public async Task<List<AnimeItem>> ScrapeSearchAsync(string query, string page = "1")
    {
        try
        {
            var url = page == "1" ? $"{_baseUrl}/?s={Uri.EscapeDataString(query)}" : $"{_baseUrl}/page/{page}/?s={Uri.EscapeDataString(query)}";
            var document = await _context.OpenAsync(url);
            var list = new List<AnimeItem>();

            foreach (var el in document.QuerySelectorAll(".listupd .bs"))
            {
                var itemUrl = el.QuerySelector("a")?.GetAttribute("href") ?? "";
                list.Add(new AnimeItem {
                    Id = itemUrl.Trim('/').Split('/').LastOrDefault() ?? "",
                    Title = CleanTitle(el.QuerySelector(".tt")?.TextContent ?? ""),
                    Thumbnail = GetThumbnail(el),
                    Type = "anime"
                });
            }
            return list;
        }
        catch { return new List<AnimeItem>(); }
    }

    public async Task<AnimeDetailModel?> ScrapeDetailAsync(string slug)
    {
        try
        {
            var document = await _context.OpenAsync($"{_baseUrl}/anime/{slug}/");
            if (document.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                var epDoc = await _context.OpenAsync($"{_baseUrl}/{slug}/");
                var actualSlug = epDoc.QuerySelector(".nvs.nvsc a")?.GetAttribute("href")?.Trim('/').Split('/').LastOrDefault();
                if (!string.IsNullOrEmpty(actualSlug)) document = await _context.OpenAsync($"{_baseUrl}/anime/{actualSlug}/");
            }

            var result = new AnimeDetailModel {
                Id = slug,
                Title = CleanTitle(document.QuerySelector(".entry-title")?.TextContent ?? ""),
                Thumbnail = GetThumbnail(document.QuerySelector(".thumb")!),
                Synopsis = document.QuerySelector(".entry-content p")?.TextContent.Trim() ?? ""
            };

            foreach (var el in document.QuerySelectorAll(".spe span"))
            {
                var text = el.TextContent;
                if (text.Contains(':'))
                {
                    var parts = text.Split(':');
                    var key = parts[0].Trim().ToLower();
                    var val = string.Join(":", parts.Skip(1)).Trim();
                    if (key.Contains("japanese") || key.Contains("judul")) result.JapaneseTitle = val;
                    else if (key.Contains("tipe")) result.Type = val;
                    else if (key.Contains("episode")) result.TotalEpisodes = val;
                    else if (key.Contains("status")) result.Status = val;
                    else if (key.Contains("durasi")) result.Duration = val;
                    else if (key.Contains("rilis") || key.Contains("aired")) result.ReleaseDate = val;
                    else if (key.Contains("skor") || key.Contains("rating")) result.Rating = val;
                    else if (key.Contains("studio")) result.Studio = val;
                }
            }

            result.Genres = document.QuerySelectorAll(".genxed a").Select(a => a.TextContent.Trim()).ToList();
            foreach (var el in document.QuerySelectorAll(".eplister ul li"))
            {
                var epUrl = el.QuerySelector("a")?.GetAttribute("href") ?? "";
                result.Episodes.Add(new EpisodeItem {
                    Id = epUrl.Trim('/').Split('/').LastOrDefault() ?? "",
                    Title = CleanTitle(el.QuerySelector(".epl-title")?.TextContent ?? ""),
                    Number = el.QuerySelector(".epl-num")?.TextContent.Trim() ?? "",
                    Date = el.QuerySelector(".epl-date")?.TextContent.Trim() ?? ""
                });
            }

            foreach (var el in document.QuerySelectorAll(".relat .bs"))
            {
                var rUrl = el.QuerySelector("a")?.GetAttribute("href") ?? "";
                result.Recommendations.Add(new AnimeItem {
                    Id = rUrl.Trim('/').Split('/').LastOrDefault() ?? "",
                    Title = CleanTitle(el.QuerySelector(".tt")?.TextContent ?? ""),
                    Thumbnail = GetThumbnail(el)
                });
            }
            return result;
        }
        catch { return null; }
    }

    public async Task<WatchData?> ScrapeWatchAsync(string epSlug)
    {
        try
        {
            var document = await _context.OpenAsync($"{_baseUrl}/{epSlug}/");
            var result = new WatchData {
                Title = document.QuerySelector(".entry-title")?.TextContent.Trim() ?? "",
                SeriesSlug = document.QuerySelector(".nvs.nvsc a")?.GetAttribute("href")?.Trim('/').Split('/').LastOrDefault() ?? ""
            };

            // 1. Mirror Options (Base64)
            foreach (var el in document.QuerySelectorAll(".mirror option"))
            {
                var value = el.GetAttribute("value");
                var name = el.TextContent.Trim();
                if (!string.IsNullOrEmpty(value))
                {
                    try {
                        var decoded = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(value));
                        var match = System.Text.RegularExpressions.Regex.Match(decoded, "src=\"([^\"]+)\"");
                        if (match.Success) result.Streams.Add(new StreamItem { Id = "mirror-" + Guid.NewGuid().ToString("N")[..4], Quality = name, Url = match.Groups[1].Value });
                    } catch { 
                        if (value.StartsWith("http")) result.Streams.Add(new StreamItem { Id = "mirror-" + Guid.NewGuid().ToString("N")[..4], Quality = name, Url = value });
                    }
                }
            }

            // 2. Default Embeds
            if (!result.Streams.Any())
            {
                foreach (var el in document.QuerySelectorAll("#pembed iframe, .player-embed iframe"))
                {
                    var src = el.GetAttribute("src") ?? el.GetAttribute("data-lazy-src") ?? el.GetAttribute("data-src");
                    if (!string.IsNullOrEmpty(src)) result.Streams.Add(new StreamItem { Id = "embed-" + Guid.NewGuid().ToString("N")[..4], Quality = "Default", Url = src });
                }
            }

            // 3. SoraUrlx (Download links as additional mirrors)
            foreach (var el in document.QuerySelectorAll(".soraurlx"))
            {
                var quality = el.QuerySelector("strong")?.TextContent.Trim() ?? "Link";
                foreach (var a in el.QuerySelectorAll("a"))
                {
                    var url = a.GetAttribute("href");
                    var server = a.TextContent.Trim();
                    if (!string.IsNullOrEmpty(url)) {
                        result.Streams.Add(new StreamItem { 
                            Id = "dl-" + Guid.NewGuid().ToString("N")[..4], 
                            Quality = $"{quality} ({server})", 
                            Url = url 
                        });
                    }
                }
            }

            return result;
        }
        catch { return null; }
    }

    public async Task<(List<AnimeItem> items, bool hasNextPage)> ScrapeAnimeListAsync(string type = "", int page = 1)
    {
        try
        {
            var url = page == 1 ? $"{_baseUrl}/anime/?type={type}&status=ongoing&order=update" : $"{_baseUrl}/anime/page/{page}/?type={type}&status=ongoing&order=update";
            var document = await _context.OpenAsync(url);
            var list = new List<AnimeItem>();

            foreach (var el in document.QuerySelectorAll(".listupd .bs"))
            {
                var itemUrl = el.QuerySelector("a")?.GetAttribute("href") ?? "";
                list.Add(new AnimeItem {
                    Id = itemUrl.Trim('/').Split('/').LastOrDefault() ?? "",
                    Title = CleanTitle(el.QuerySelector(".tt")?.TextContent ?? ""),
                    Thumbnail = GetThumbnail(el),
                    Episode = el.QuerySelector(".epx")?.TextContent.Trim().Replace("Ep ", "").Replace("Episode ", "") ?? "",
                    Rating = el.QuerySelector(".numscore")?.TextContent.Trim() ?? "0",
                    Type = "anime"
                });
            }
            var hasNext = document.QuerySelector(".pagination .next") != null;
            return (list, hasNext);
        }
        catch { return (new List<AnimeItem>(), false); }
    }

    public async Task<(List<AnimeItem> items, bool hasNextPage)> ScrapeMovieListAsync(int page = 1)
    {
        try
        {
            var url = page == 1 ? $"{_baseUrl}/movie/" : $"{_baseUrl}/movie/page/{page}/";
            var document = await _context.OpenAsync(url);
            var list = new List<AnimeItem>();

            foreach (var el in document.QuerySelectorAll(".listupd .bs"))
            {
                var itemUrl = el.QuerySelector("a")?.GetAttribute("href") ?? "";
                list.Add(new AnimeItem {
                    Id = itemUrl.Trim('/').Split('/').LastOrDefault() ?? "",
                    Title = CleanTitle(el.QuerySelector(".tt")?.TextContent ?? ""),
                    Thumbnail = GetThumbnail(el),
                    Rating = el.QuerySelector(".numscore")?.TextContent.Trim() ?? "0",
                    Type = "movie"
                });
            }
            var hasNext = document.QuerySelector(".pagination .next") != null;
            return (list, hasNext);
        }
        catch { return (new List<AnimeItem>(), false); }
    }

    public async Task<List<(string id, string name)>> ScrapeGenreListAsync()
    {
        try
        {
            var document = await _context.OpenAsync($"{_baseUrl}/genres/");
            var genres = new List<(string id, string name)>();
            foreach (var el in document.QuerySelectorAll(".taxindex li a"))
            {
                var name = el.QuerySelector(".name")?.TextContent.Trim() ?? "";
                var url = el.GetAttribute("href") ?? "";
                var id = url.Trim('/').Split('/').LastOrDefault() ?? "";
                if (!string.IsNullOrEmpty(id) && !string.IsNullOrEmpty(name)) genres.Add((id, name));
            }
            return genres;
        }
        catch { return new List<(string id, string name)>(); }
    }

    public async Task<(List<AnimeItem> items, bool hasNextPage)> ScrapeGenreDetailAsync(string genreId, int page = 1)
    {
        try
        {
            var url = page == 1 ? $"{_baseUrl}/genres/{genreId}/" : $"{_baseUrl}/genres/{genreId}/page/{page}/";
            var document = await _context.OpenAsync(url);
            var list = new List<AnimeItem>();

            foreach (var el in document.QuerySelectorAll(".listupd .bs"))
            {
                var itemUrl = el.QuerySelector("a")?.GetAttribute("href") ?? "";
                list.Add(new AnimeItem {
                    Id = itemUrl.Trim('/').Split('/').LastOrDefault() ?? "",
                    Title = CleanTitle(el.QuerySelector(".tt")?.TextContent ?? ""),
                    Thumbnail = GetThumbnail(el),
                    Episode = el.QuerySelector(".epx")?.TextContent.Trim().Replace("Ep ", "").Replace("Episode ", "") ?? "",
                    Rating = el.QuerySelector(".numscore")?.TextContent.Trim() ?? "0",
                    Type = "anime"
                });
            }
            var hasNext = document.QuerySelector(".pagination .next") != null;
            return (list, hasNext);
        }
        catch { return (new List<AnimeItem>(), false); }
    }

    public async Task<List<ScheduleGroup>> ScrapeScheduleAsync()
    {
        try
        {
            var document = await _context.OpenAsync($"{_baseUrl}/jadwal-rilis/");
            var schedule = new List<ScheduleGroup>();
            var dayMap = new Dictionary<string, string> {
                { "Senin", "Monday" }, { "Selasa", "Tuesday" }, { "Rabu", "Wednesday" }, 
                { "Kamis", "Thursday" }, { "Jumat", "Friday" }, { "Jum'at", "Friday" }, 
                { "Sabtu", "Saturday" }, { "Minggu", "Sunday" }
            };

            foreach (var box in document.QuerySelectorAll(".bixbox.schedulepage"))
            {
                var dayIndo = box.QuerySelector("h3 span")?.TextContent.Trim() ?? "";
                var dayEng = dayMap.ContainsKey(dayIndo) ? dayMap[dayIndo] : dayIndo;
                var animeList = new List<AnimeItem>();

                foreach (var el in box.QuerySelectorAll(".listupd .bs"))
                {
                    var url = el.QuerySelector("a")?.GetAttribute("href") ?? "";
                    animeList.Add(new AnimeItem {
                        Id = url.Trim('/').Split('/').LastOrDefault() ?? "",
                        Title = CleanTitle(el.QuerySelector(".tt")?.TextContent ?? ""),
                        Thumbnail = GetThumbnail(el)
                    });
                }

                if (animeList.Any()) schedule.Add(new ScheduleGroup { Day = dayEng, AnimeList = animeList });
            }
            return schedule;
        }
        catch { return new List<ScheduleGroup>(); }
    }

    public async Task<(List<AnimeItem> items, bool hasNextPage)> ScrapeDonghuaListAsync(int page = 1)
    {
        return await ScrapeGenreDetailAsync("donghua", page);
    }

    public async Task<(List<AnimeItem> items, bool hasNextPage)> ScrapeTokusatsuListAsync(int page = 1)
    {
        return await ScrapeGenreDetailAsync("tokusatsu", page);
    }
}

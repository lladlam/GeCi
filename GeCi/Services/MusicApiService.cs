using System.Diagnostics;
using System.Net.Http;
using System.Text;
using GeCi.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace GeCi.Services;

public class MusicApiService : IDisposable
{
    private readonly HttpClient _httpClient;

    public MusicApiService()
    {
        _httpClient = new HttpClient();
        _httpClient.DefaultRequestHeaders.Add("User-Agent",
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
        _httpClient.DefaultRequestHeaders.Add("Referer", "https://music.163.com/");
        _httpClient.DefaultRequestHeaders.Add("Origin", "https://music.163.com");
        var cookie = "NMTID=" + Guid.NewGuid() + "; _ntes_nnid=" + Guid.NewGuid() + "," + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        _httpClient.DefaultRequestHeaders.Add("Cookie", cookie);
    }

    public async Task<SongSearchResult?> SearchSongAsync(string title, string artist)
    {
        Log($"搜索: [{title}] [{artist}]");

        var result = await SearchNeteaseAsync(title, artist);
        if (result != null) return result;

        Log("网易云失败，尝试QQ音乐...");
        result = await SearchQQMusicAsync(title, artist);
        if (result != null) return result;

        Log("所有源均未匹配");
        return null;
    }

    public async Task<(string lyric, string? translation)> GetLyricAsync(SongSearchResult song)
    {
        if (song.Source == MusicSource.QQMusic)
        {
            return await GetQQMusicLyricAsync(song.SongId);
        }
        return await GetNeteaseLyricAsync(song.SongId);
    }

    #region 网易云

    private async Task<SongSearchResult?> SearchNeteaseAsync(string title, string artist)
    {
        try
        {
            var keyword = $"{title} {artist}";
            var form = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                { "s", keyword }, { "type", "1" }, { "limit", "10" }, { "offset", "0" }
            });
            var resp = await _httpClient.PostAsync("https://music.163.com/api/search/get", form);
            var body = await resp.Content.ReadAsStringAsync();
            var obj = JObject.Parse(body);

            if (obj["code"]?.ToString() != "200") { Log($"网易云搜索 code={obj["code"]}"); return null; }

            var songs = obj["result"]?["songs"];
            if (songs == null || !songs.Any()) { Log("网易云搜索无结果"); return null; }

            Log($"网易云找到 {songs.Count()} 首");

            var best = FindBestMatch(songs, title, artist, "name", "artists");
            if (best == null) return null;

            var songId = best["id"]?.ToString() ?? "";
            var picUrl = await GetNeteasePicUrlAsync(songId);

            return new SongSearchResult
            {
                Source = MusicSource.Netease,
                SongId = songId,
                Title = best["name"]?.ToString() ?? "",
                Artist = string.Join(", ", best["artists"]?.Select(a => a["name"]?.ToString() ?? "") ?? []),
                Album = best["album"]?["name"]?.ToString() ?? "",
                CoverUrl = picUrl,
                DurationMs = best["duration"]?.Value<long>() ?? 0
            };
        }
        catch (Exception ex) { Log($"网易云异常: {ex.Message}"); return null; }
    }

    private async Task<string?> GetNeteasePicUrlAsync(string songId)
    {
        try
        {
            var resp = await _httpClient.GetAsync($"https://music.163.com/api/song/detail?id={songId}&ids=[{songId}]");
            var body = await resp.Content.ReadAsStringAsync();
            var pic = JObject.Parse(body)["songs"]?.FirstOrDefault()?["album"]?["picUrl"]?.ToString();
            Log($"网易云封面: {pic}");
            return pic;
        }
        catch (Exception ex) { Log($"获取封面异常: {ex.Message}"); return null; }
    }

    private async Task<(string lyric, string? translation)> GetNeteaseLyricAsync(string songId)
    {
        try
        {
            var resp = await _httpClient.GetAsync($"https://music.163.com/api/song/lyric?id={songId}&lv=-1&tv=-1");
            var body = await resp.Content.ReadAsStringAsync();
            var obj = JObject.Parse(body);
            if (obj["code"]?.ToString() != "200") return ("", null);
            var lrc = obj["lrc"]?["lyric"]?.ToString() ?? "";
            var trans = obj["tlyric"]?["lyric"]?.ToString();
            Log($"网易云歌词: {lrc.Length} chars, 翻译: {trans?.Length ?? 0} chars");
            return (lrc, string.IsNullOrEmpty(trans) ? null : trans);
        }
        catch (Exception ex) { Log($"网易云歌词异常: {ex.Message}"); return ("", null); }
    }

    #endregion

    #region QQ音乐

    private async Task<SongSearchResult?> SearchQQMusicAsync(string title, string artist)
    {
        try
        {
            var keyword = $"{title} {artist}";
            var payload = new
            {
                req_1 = new
                {
                    method = "DoSearchForQQMusicDesktop",
                    module = "music.search.SearchCgiService",
                    param = new { num_per_page = 10, page_num = 1, query = keyword, search_type = 1 }
                }
            };

            var json = JsonConvert.SerializeObject(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var resp = await _httpClient.PostAsync("https://u.y.qq.com/cgi-bin/musicu.fcg", content);
            var body = await resp.Content.ReadAsStringAsync();
            var obj = JObject.Parse(body);

            var code = obj["req_1"]?["code"]?.ToString();
            if (code != "0") { Log($"QQ音乐搜索 code={code}"); return null; }

            var songList = obj["req_1"]?["data"]?["body"]?["song"]?["list"];
            if (songList == null || !songList.Any()) { Log("QQ音乐搜索无结果"); return null; }

            Log($"QQ音乐找到 {songList.Count()} 首");

            var best = FindBestMatch(songList, title, artist, "title", "singer");
            if (best == null) return null;

            var songMid = best["mid"]?.ToString() ?? "";
            var songName = best["title"]?.ToString() ?? best["name"]?.ToString() ?? "";
            var singers = best["singer"]?.Select(s => s["name"]?.ToString() ?? "").ToArray() ?? [];
            var albumName = best["album"]?["title"]?.ToString() ?? "";
            var albumMid = best["album"]?["mid"]?.ToString() ?? "";
            var picUrl = !string.IsNullOrEmpty(albumMid)
                ? $"https://y.qq.com/music/photo_new/T002R800x800M000{albumMid}.jpg"
                : null;

            Log($"QQ音乐最佳匹配: mid={songMid}, name={songName}, singers={string.Join(",", singers)}");

            return new SongSearchResult
            {
                Source = MusicSource.QQMusic,
                SongId = songMid,
                Title = songName,
                Artist = string.Join(", ", singers),
                Album = albumName,
                CoverUrl = picUrl,
                DurationMs = (best["interval"]?.Value<long>() ?? 0) * 1000
            };
        }
        catch (Exception ex) { Log($"QQ音乐异常: {ex.Message}"); return null; }
    }

    private async Task<(string lyric, string? translation)> GetQQMusicLyricAsync(string songMid)
    {
        try
        {
            var form = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                { "version", "15" }, { "miniversion", "82" }, { "lrctype", "4" }, { "musicid", songMid }
            });

            var resp = await _httpClient.PostAsync("https://c.y.qq.com/qqmusic/fcgi-bin/lyric_download.fcg", form);
            var body = await resp.Content.ReadAsStringAsync();

            body = body.Replace("<!--", "").Replace("-->", "");

            var lrc = ExtractXmlContent(body, "content");
            var trans = ExtractXmlContent(body, "contentts");

            Log($"QQ音乐歌词: {lrc?.Length ?? 0} chars, 翻译: {trans?.Length ?? 0} chars");
            return (lrc ?? "", string.IsNullOrEmpty(trans) ? null : trans);
        }
        catch (Exception ex) { Log($"QQ音乐歌词异常: {ex.Message}"); return ("", null); }
    }

    private static string? ExtractXmlContent(string xml, string tagName)
    {
        try
        {
            var doc = new System.Xml.XmlDocument();
            doc.LoadXml(xml);
            var nodes = doc.GetElementsByTagName(tagName);
            if (nodes.Count == 0) return null;
            var text = nodes[0]?.InnerText;
            if (string.IsNullOrWhiteSpace(text)) return null;
            text = text.Trim();
            if (IsHexString(text))
            {
                try { text = DecryptQQHexLyric(text); } catch { }
            }
            return text;
        }
        catch { return null; }
    }

    private static bool IsHexString(string s)
    {
        if (string.IsNullOrEmpty(s)) return false;
        foreach (var c in s)
        {
            if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F')))
                return false;
        }
        return true;
    }

    private static string DecryptQQHexLyric(string hex)
    {
        var bytes = new byte[hex.Length / 2];
        for (var i = 0; i < bytes.Length; i++)
            bytes[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);

        using var ms = new MemoryStream(bytes);
        using var ds = new System.IO.Compression.GZipStream(ms, System.IO.Compression.CompressionMode.Decompress);
        using var reader = new StreamReader(ds, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    #endregion

    private static JToken? FindBestMatch(JToken songs, string title, string artist, string nameField, string artistField)
    {
        var titleLower = title.ToLowerInvariant();
        var artistLower = artist.ToLowerInvariant();

        foreach (var song in songs)
        {
            var sn = (song[nameField]?.ToString() ?? "").ToLowerInvariant();
            var arts = song[artistField]?.Select(a => (a["name"]?.ToString() ?? "").ToLowerInvariant()).ToArray() ?? [];

            if (sn == titleLower)
            {
                foreach (var a in arts)
                    if (a.Contains(artistLower) || artistLower.Contains(a)) return song;
            }
        }

        foreach (var song in songs)
        {
            var arts = song[artistField]?.Select(a => (a["name"]?.ToString() ?? "").ToLowerInvariant()).ToArray() ?? [];
            foreach (var a in arts)
                if (a.Contains(artistLower) || artistLower.Contains(a)) return song;
        }

        return songs.FirstOrDefault();
    }

    private static void Log(string msg) => Debug.WriteLine($"[MusicApi] {msg}");

    public void Dispose() => _httpClient.Dispose();
}

public enum MusicSource { Netease, QQMusic }

public class SongSearchResult
{
    public MusicSource Source { get; set; }
    public string SongId { get; set; } = "";
    public string Title { get; set; } = "";
    public string Artist { get; set; } = "";
    public string Album { get; set; } = "";
    public string? CoverUrl { get; set; }
    public long DurationMs { get; set; }
}

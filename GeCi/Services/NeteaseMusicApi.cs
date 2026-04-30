using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text;
using GeCi.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace GeCi.Services;

public class NeteaseMusicApi : IDisposable
{
    private readonly HttpClient _httpClient;

    public NeteaseMusicApi()
    {
        _httpClient = new HttpClient();
        _httpClient.DefaultRequestHeaders.Add("User-Agent",
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
        _httpClient.DefaultRequestHeaders.Add("Referer", "https://music.163.com/");
        _httpClient.DefaultRequestHeaders.Add("Origin", "https://music.163.com");
        var cookie = "NMTID=" + Guid.NewGuid().ToString() + "; _ntes_nnid=" + Guid.NewGuid().ToString() + "," + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString();
        _httpClient.DefaultRequestHeaders.Add("Cookie", cookie);
    }

    public async Task<SongSearchResult?> SearchSongAsync(string title, string artist)
    {
        Log($"搜索: title={title}, artist={artist}");
        try
        {
            var keyword = $"{title} {artist}";
            var form = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                { "s", keyword },
                { "type", "1" },
                { "limit", "10" },
                { "offset", "0" }
            });

            var resp = await _httpClient.PostAsync("https://music.163.com/api/search/get", form);
            var body = await resp.Content.ReadAsStringAsync();
            Log($"搜索响应 code={JObject.Parse(body)["code"]}");

            var obj = JObject.Parse(body);
            if (obj["code"]?.ToString() != "200") return null;

            var songs = obj["result"]?["songs"];
            if (songs == null || !songs.Any())
            {
                Log("搜索结果为空");
                return null;
            }

            Log($"找到 {songs.Count()} 首歌曲");

            var best = FindBestMatch(songs, title, artist);
            if (best == null) return null;

            var songId = best["id"]?.ToString() ?? "";
            var songName = best["name"]?.ToString() ?? "";
            var artists = best["artists"]?.Select(a => a["name"]?.ToString() ?? "").ToArray() ?? [];
            var albumName = best["album"]?["name"]?.ToString() ?? "";
            var duration = best["duration"]?.Value<long>() ?? 0;

            Log($"最佳匹配: id={songId}, name={songName}, artists={string.Join(",", artists)}");

            var picUrl = await GetSongPicUrlAsync(songId);

            return new SongSearchResult
            {
                SongId = songId,
                Title = songName,
                Artist = string.Join(", ", artists),
                Album = albumName,
                CoverUrl = picUrl,
                DurationMs = duration
            };
        }
        catch (Exception ex)
        {
            Log($"搜索异常: {ex.Message}");
            return null;
        }
    }

    private async Task<string?> GetSongPicUrlAsync(string songId)
    {
        try
        {
            var url = $"https://music.163.com/api/song/detail?id={songId}&ids=[{songId}]";
            var resp = await _httpClient.GetAsync(url);
            var body = await resp.Content.ReadAsStringAsync();
            var obj = JObject.Parse(body);
            if (obj["code"]?.ToString() != "200") return null;
            var picUrl = obj["songs"]?.FirstOrDefault()?["album"]?["picUrl"]?.ToString();
            Log($"封面URL: {picUrl}");
            return picUrl;
        }
        catch (Exception ex)
        {
            Log($"获取封面异常: {ex.Message}");
            return null;
        }
    }

    public async Task<(string lyric, string? translation)> GetLyricAsync(string songId)
    {
        Log($"获取歌词: songId={songId}");
        try
        {
            var url = $"https://music.163.com/api/song/lyric?id={songId}&lv=-1&tv=-1&rv=-1";
            var resp = await _httpClient.GetAsync(url);
            var body = await resp.Content.ReadAsStringAsync();
            Log($"歌词响应 ({body.Length} chars): {body[..Math.Min(200, body.Length)]}");

            var obj = JObject.Parse(body);
            if (obj["code"]?.ToString() != "200") return (string.Empty, null);

            var lrc = obj["lrc"]?["lyric"]?.ToString() ?? "";
            var tlyric = obj["tlyric"]?["lyric"]?.ToString();

            Log($"歌词长度={lrc.Length}, 翻译={tlyric?.Length ?? 0}");
            return (lrc, string.IsNullOrEmpty(tlyric) ? null : tlyric);
        }
        catch (Exception ex)
        {
            Log($"获取歌词异常: {ex.Message}");
            return (string.Empty, null);
        }
    }

    private static JToken? FindBestMatch(JToken songs, string title, string artist)
    {
        foreach (var song in songs)
        {
            var songName = song["name"]?.ToString() ?? "";
            var songArtists = song["artists"]?.Select(a => a["name"]?.ToString() ?? "").ToArray() ?? [];

            if (songName.Equals(title, StringComparison.OrdinalIgnoreCase))
            {
                foreach (var a in songArtists)
                {
                    if (a.Contains(artist, StringComparison.OrdinalIgnoreCase) ||
                        artist.Contains(a, StringComparison.OrdinalIgnoreCase))
                    {
                        return song;
                    }
                }
            }
        }

        foreach (var song in songs)
        {
            var songArtists = song["artists"]?.Select(a => a["name"]?.ToString() ?? "").ToArray() ?? [];
            foreach (var a in songArtists)
            {
                if (a.Contains(artist, StringComparison.OrdinalIgnoreCase) ||
                    artist.Contains(a, StringComparison.OrdinalIgnoreCase))
                {
                    return song;
                }
            }
        }

        return songs.FirstOrDefault();
    }

    private static void Log(string msg)
    {
        Debug.WriteLine($"[NeteaseApi] {msg}");
    }

    public void Dispose()
    {
        _httpClient.Dispose();
    }
}

public class SongSearchResult
{
    public string SongId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Artist { get; set; } = string.Empty;
    public string Album { get; set; } = string.Empty;
    public string? CoverUrl { get; set; }
    public long DurationMs { get; set; }
}

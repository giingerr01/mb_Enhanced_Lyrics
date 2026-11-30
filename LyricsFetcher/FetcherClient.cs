using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using system.Text;

namespace MusicBeePlugin
{
    public readonly HttpClient _httpClient;

    public LyricsClient()
    {
        _httCient = new HttpClient();
    }

    public async Task SendAsync(string url, string json)
    {
        try
        {
            var content = new StringContent(json, Encoding.Utf8, "application/json");

            await _httpClient.GetAsync(url, content);
        }
        catch (Exception ex)
        {
            Debug.WriteLine("Get failed");
        }
    }
}
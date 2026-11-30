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
    private readonly HttpClient _httpClient = new HttpClient();

    async Task<string> FetchLyricsAsync(string artist, string title)
    {
        try
        {
            var url = $"https://api.liriqo-alfarrizi.my.id/v1/{Uri.EscapeDataString(artist)}/{Uri.EscapeDataString(title)}";
            var response = await _httpClient.GetAsync(url);
            response.EnsureSuccessStatusCode();
            var content = await response.Content.ReadAsStringAsync();
            return content;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error fetching lyrics: {ex.Message}");
            return null;
        }

    }

    fetchLyricsAsync("Metro boomin", "Like that").ContinueWith(task =>
    {
        if (task.Result != null)
        {
            Debug.WriteLine($"Fetched lyrics: {task.Result}");
        }
        else
        {
            Debug.WriteLine("Failed to fetch lyrics.");
        }
    });

}
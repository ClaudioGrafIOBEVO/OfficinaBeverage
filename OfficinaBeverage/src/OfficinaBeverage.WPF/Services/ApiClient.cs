using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using OfficinaBeverage.Application.DTOs;
using OfficinaBeverage.Application.Features.OrdiniLavoro;
using OfficinaBeverage.Domain.Enums;

namespace Officina.WPF.Services;

public static class TokenStore
{
    public static string? Token { get; set; }
}

public class ApiClient
{
    private readonly HttpClient _http;

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
    };

    public ApiClient(HttpClient http) => _http = http;

    private void SetAuthHeader()
    {
        if (!string.IsNullOrEmpty(TokenStore.Token))
            _http.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", TokenStore.Token);
    }

    public HttpClient GetHttpClient()
    {
        SetAuthHeader();
        return _http;
    }

    public async Task<TokenDto?> LoginAsync(string email, string password)
    {
        var resp = await _http.PostAsJsonAsync("api/auth/login", new LoginDto(email, password));
        if (!resp.IsSuccessStatusCode) return null;
        var token = await resp.Content.ReadFromJsonAsync<TokenDto>(JsonOpts);
        if (token != null)
        {
            TokenStore.Token = token.AccessToken;
            _http.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token.AccessToken);
        }
        return token;
    }

    public void Logout()
    {
        TokenStore.Token = null;
        _http.DefaultRequestHeaders.Authorization = null;
    }

    public async Task<PagedResult<OrdineDto>?> GetOrdiniAsync(
        StatoOrdine? stato = null, int? tecnicoId = null, int page = 1)
    {
        SetAuthHeader();
        var query = $"api/ordini?pageNumber={page}";
        if (stato.HasValue) query += $"&stato={stato}";
        if (tecnicoId.HasValue) query += $"&tecnicoId={tecnicoId}";
        return await _http.GetFromJsonAsync<PagedResult<OrdineDto>>(query, JsonOpts);
    }

    public async Task<OrdineDto?> GetOrdineAsync(int id)
    {
        SetAuthHeader();
        return await _http.GetFromJsonAsync<OrdineDto>($"api/ordini/{id}", JsonOpts);
    }

    public async Task<OrdineDto?> CreaOrdineAsync(CreaOrdineDto dto)
    {
        SetAuthHeader();
        var resp = await _http.PostAsJsonAsync("api/ordini", dto);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<OrdineDto>(JsonOpts);
    }

    public async Task<FaseDto?> AvanzaFaseAsync(AvanzaFaseDto dto)
    {
        SetAuthHeader();
        var resp = await _http.PutAsJsonAsync($"api/ordini/{dto.OrdineId}/fase", dto);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<FaseDto>(JsonOpts);
    }

    public async Task<IEnumerable<ImpiantoDto>?> GetImpiantiAsync(StatoImpianto? stato = null)
    {
        SetAuthHeader();
        var query = stato.HasValue ? $"api/impianti?stato={stato}" : "api/impianti";
        return await _http.GetFromJsonAsync<IEnumerable<ImpiantoDto>>(query, JsonOpts);
    }

    public async Task<ImpiantoDto?> GetImpiantoBySeriale(string seriale)
    {
        SetAuthHeader();
        return await _http.GetFromJsonAsync<ImpiantoDto>($"api/impianti/seriale/{seriale}", JsonOpts);
    }

    public async Task<ImpiantoDto?> CreaImpiantoAsync(CreaImpiantoDto dto)
    {
        SetAuthHeader();
        var resp = await _http.PostAsJsonAsync("api/impianti", dto);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<ImpiantoDto>(JsonOpts);
    }

    public async Task<IEnumerable<GiacenzaDto>?> GetGiacenzeAsync(
        int? magazzinoId = null, bool soloSottoSoglia = false)
    {
        SetAuthHeader();
        var query = $"api/magazzino/giacenze?soloSottoSoglia={soloSottoSoglia}";
        if (magazzinoId.HasValue) query += $"&magazzinoId={magazzinoId}";
        return await _http.GetFromJsonAsync<IEnumerable<GiacenzaDto>>(query, JsonOpts);
    }

    public async Task<PagedResult<MovimentoDto>?> GetMovimentiAsync(
        int? magazzinoId = null, DateTime? dal = null, DateTime? al = null, int page = 1)
    {
        SetAuthHeader();
        var query = $"api/magazzino/movimenti?pageNumber={page}";
        if (magazzinoId.HasValue) query += $"&magazzinoId={magazzinoId}";
        if (dal.HasValue) query += $"&dal={dal:yyyy-MM-dd}";
        if (al.HasValue) query += $"&al={al:yyyy-MM-dd}";
        return await _http.GetFromJsonAsync<PagedResult<MovimentoDto>>(query, JsonOpts);
    }

    public async Task<MovimentoDto?> RegistraMovimentoAsync(CreaMovimentoDto dto)
    {
        SetAuthHeader();
        var resp = await _http.PostAsJsonAsync("api/magazzino/movimenti", dto);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<MovimentoDto>(JsonOpts);
    }

    public async Task<IEnumerable<GiacenzaDto>?> GetAlertScorteAsync()
    {
        SetAuthHeader();
        return await _http.GetFromJsonAsync<IEnumerable<GiacenzaDto>>("api/magazzino/alert", JsonOpts);
    }

    public async Task<bool> CaricaAllegatoAsync(int impiantoId, string filePath)
    {
        SetAuthHeader();
        using var content = new MultipartFormDataContent();
        var fileBytes = await File.ReadAllBytesAsync(filePath);
        var fileContent = new ByteArrayContent(fileBytes);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        content.Add(fileContent, "file", Path.GetFileName(filePath));
        var resp = await _http.PostAsync($"api/impianti/{impiantoId}/allegati", content);
        return resp.IsSuccessStatusCode;
    }
}

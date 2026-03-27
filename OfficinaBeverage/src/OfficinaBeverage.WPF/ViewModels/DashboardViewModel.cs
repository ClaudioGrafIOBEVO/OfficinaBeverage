using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OfficinaBeverage.Application.DTOs;
using OfficinaBeverage.Domain.Enums;
using Officina.WPF.Services;

namespace Officina.WPF.ViewModels;

public partial class DashboardViewModel : BaseViewModel
{
    private readonly ApiClient _api;

    [ObservableProperty] private int ordiniAperti;
    [ObservableProperty] private int ordiniUrgenti;
    [ObservableProperty] private int ordiniInCollaudo;
    [ObservableProperty] private int impiantiInOfficina;
    [ObservableProperty] private int articoliSottoSoglia;

    [ObservableProperty] private List<OrdineDto> ordiniRecenti = new();
    [ObservableProperty] private List<GiacenzaDto> alertScorte = new();

    public string BenvenutoMessaggio =>
        $"Buongiorno, {SessioneUtente.Corrente?.Nome} — {DateTime.Now:dddd dd MMMM yyyy}";

    public DashboardViewModel(ApiClient api) => _api = api;

    [RelayCommand]
    public async Task CaricaAsync()
    {
        await RunAsync(async () =>
        {
            // Carica ordini aperti
            var ordiniResult = await _api.GetOrdiniAsync(stato: StatoOrdine.Aperto);
            if (ordiniResult != null)
            {
                OrdiniAperti = ordiniResult.TotalCount;
                OrdiniRecenti = ordiniResult.Items
                    .OrderByDescending(o => o.DataApertura)
                    .Take(8)
                    .ToList();
                OrdiniUrgenti = ordiniResult.Items.Count(o => o.Priorita >= 1);
            }

            var inCollaudo = await _api.GetOrdiniAsync(stato: StatoOrdine.InCollaudo);
            OrdiniInCollaudo = inCollaudo?.TotalCount ?? 0;

            // Carica impianti in officina
            var impianti = await _api.GetImpiantiAsync(stato: StatoImpianto.InLavorazione);
            ImpiantiInOfficina = impianti?.Count() ?? 0;

            // Carica alert scorte
            if (SessioneUtente.IsMagazziniere)
            {
                var alert = await _api.GetAlertScorteAsync();
                AlertScorte = alert?.ToList() ?? new();
                ArticoliSottoSoglia = AlertScorte.Count;
            }

            SetStatus($"Aggiornato alle {DateTime.Now:HH:mm}");
        }, "Caricamento dashboard...");
    }
}

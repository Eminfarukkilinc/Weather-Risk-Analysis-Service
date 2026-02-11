using Grpc.Core;
using RiskAnalizServisi; // Proto namespace'i

namespace RiskAnalizServisi.Services
{
    public class RiskService : PollutionRisk.PollutionRiskBase
    {
        private readonly ILogger<RiskService> _logger;

        public RiskService(ILogger<RiskService> logger)
        {
            _logger = logger;
        }

        public override Task<RiskReport> AnalyzeRisk(MeasurementData request, ServerCallContext context)
        {
            //1. Loglama: Server'a ne geldiðini konsolda görelim
            _logger.LogInformation($"Analiz Talebi -> ID: {request.MeasureId}, Temp: {request.Temperature}, PM2.5: {request.Pm25Value}, Nem: {request.Humidity}");

            //Rapor deðiþkenlerimiz
            bool isRisky = false;
            string riskLevel = "NORMAL";
            List<string> uyariMesajlari = new List<string>(); // Birden fazla uyarýyý toplamak için liste

            //A. SICAKLIK ANALÝZÝ
            if (request.Temperature > 40)
            {
                isRisky = true;
                riskLevel = "YÜKSEK"; 
                uyariMesajlari.Add("AÞIRI SICAK: Güneþ çarpmasý riski! Dýþarý çýkmayýn.");
            }
            else if (request.Temperature < -10)
            {
                isRisky = true;
                riskLevel = "YÜKSEK"; 
                uyariMesajlari.Add("DONDURUCU SOÐUK: Hipotermi riski! Kalýn giyinin.");
            }

            //B. HAVA KÝRLÝLÝÐÝ ANALÝZÝ (PM2.5)
            //Dünya Saðlýk Örgütü sýnýrý genelde 25-50 arasýdýr, biz 50 alalým.
            if (request.Pm25Value > 50)
            {
                isRisky = true;
                uyariMesajlari.Add("HAVA KÝRLÝLÝÐÝ: Solunum maskesi takmanýz önerilir.");
                riskLevel = "TEHLÝKELÝ"; //Kirlilik varsa seviyeyi direkt yükseltelim
            }

            //C. NEM VE ISI BÝRLEÞÝMÝ
            //Sýcaklýk 30'un üstündeyse ve Nem %70'ten fazlaysa hava çok daha sýcak hissedilir.
            if (request.Temperature > 30 && request.Humidity > 70)
            {
                isRisky = true;
                uyariMesajlari.Add("YÜKSEK NEM: Hissedilen sýcaklýk çok yüksek, sývý tüketin.");
                riskLevel = "YÜKSEK";
            }

            //SONUÇ HAZIRLAMA

            //Eðer hiç uyarý yoksa varsayýlan mesajý ayarla
            string finalMessage = uyariMesajlari.Count > 0
                ? string.Join(" | ", uyariMesajlari) //Uyarýlarý " | " ile birleþtir
                : "Hava deðerleri mevsim normallerinde. Risk yok.";

            if (uyariMesajlari.Count >= 2) //Eðer 2'den fazla kötü durum varsa seviye KRÝTÝK olsun
            {
                riskLevel = "KRÝTÝK";
            }

            //cevabý return ediyoruz
            return Task.FromResult(new RiskReport
            {
                IsRisky = isRisky,
                RiskLevel = riskLevel,
                Message = finalMessage
            });
        }
    }
}
using System.Security.Cryptography;
using System.Text;
using ArtsakhApp.Application._Settings;
using ArtsakhApp.Application.TimeProvider;
using Newtonsoft.Json;
using Serilog;

namespace ArtsakhApp.Application.SmsSender;
public class SmsSenderService: ISmsSenderService
{
    private readonly IApplicationSettings _settings; 
    private readonly HttpClient _httpClient;

    public SmsSenderService(
        IApplicationSettings settings,
        IDateTime dateTime,
        HttpClient httpClient)
    {
        _settings = settings;
        _httpClient = httpClient;
    }

    public async Task<bool> SendMessage(string phoneNumber, string message)
    {
        if (_settings.SmsSenderSetting.TestMode)
        {
            return true;
        }

        string senderUrl = _settings.SmsSenderSetting.SenderUrl ?? throw new InvalidOperationException("SenderUrl cannot be null.");

        if (!phoneNumber.StartsWith("374"))
        {
            phoneNumber = "374" + phoneNumber.TrimStart('0');
        }

        try
        {
            var requestBody = new
            {
                login = _settings.SmsSenderSetting.Login,
                password = _settings.SmsSenderSetting.Password,
                phone = phoneNumber,
                message
            };

            var jsonRequest = JsonConvert.SerializeObject(requestBody);
            var content = new StringContent(jsonRequest, Encoding.UTF8, "application/json");

            HttpResponseMessage response = await _httpClient.PostAsync(senderUrl, content);
            string responseContent = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Log.Logger.Error($"SMS sending failed. URL: {senderUrl}, StatusCode: {response.StatusCode}, Response: {responseContent}");
                return false;
            }

            var responseObj = JsonConvert.DeserializeObject<SmsApiResponse>(responseContent);
            if (responseObj?.Status != "success")
            {
                Log.Logger.Error($"SMS API returned an error. URL: {senderUrl}, Message: {responseObj?.Message}");
                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            Log.Logger.Error(ex, $"Error sending SMS. URL: {senderUrl}");
            return false;
        }
    }

    public string GenerateTempCode()
    {
        const string numbers = "0123456789";
        Random random = new Random();

        var codeChars = new char[6];
        for (int i = 0; i < codeChars.Length; i++)
        {
            codeChars[i] = numbers[random.Next(numbers.Length)];
        }

        return new string(codeChars);
    }

    private void Shuffle(char[] array, Random rng)
    {
        int n = array.Length;
        while (n > 1)
        {
            int k = rng.Next(n--);
            (array[n], array[k]) = (array[k], array[n]);
        }
    }

    public string HashTempCode(string tempCode)
    {
        if (string.IsNullOrEmpty(tempCode))
            throw new ArgumentException("Temporary code must not be empty", nameof(tempCode));
        if (string.IsNullOrEmpty(_settings.SmsSenderSetting.TempCodeHashKey))
            throw new ArgumentException("Key must not be empty");

        byte[] keyBytes = Encoding.UTF8.GetBytes(_settings.SmsSenderSetting.TempCodeHashKey);

        using var hmac = new HMACSHA256(keyBytes);
        byte[] tempCodeBytes = Encoding.UTF8.GetBytes(tempCode);
        byte[] hashBytes = hmac.ComputeHash(tempCodeBytes);

        return BitConverter.ToString(hashBytes).Replace("-", "").ToLowerInvariant();
    }

    public class SmsApiResponse
    {
        public string Status { get; set; }
        public string Message { get; set; }
    }
}

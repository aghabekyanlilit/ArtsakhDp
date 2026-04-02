using System.Security.Cryptography;
using System.Text;
using ArtsakhApp.Application._Settings;
using ArtsakhApp.Application.SmsSender.Models;
using Newtonsoft.Json;
using Serilog;

namespace ArtsakhApp.Application.SmsSender;
public class SmsSenderService : ISmsSenderService
{
    private readonly IApplicationSettings _settings; 
    private readonly HttpClient _httpClient;

    public SmsSenderService(
        IApplicationSettings settings,
        HttpClient httpClient)
    {
        _settings = settings;
        _httpClient = httpClient;
    }

    public async Task<SmsSendResult> SendMessage(string phoneNumber, string message)
    {
        if (_settings.SmsSenderSetting.TestMode)
        {
            return new SmsSendResult { Success = true, MessageId = 123456 };
        }

        string senderUrl = _settings.SmsSenderSetting.SenderUrl ?? throw new InvalidOperationException("SenderUrl cannot be null.");
        string login = _settings.SmsSenderSetting.Login ?? throw new InvalidOperationException("Login cannot be null.");
        string password = _settings.SmsSenderSetting.Password ?? throw new InvalidOperationException("Password cannot be null.");
        string originator = _settings.SmsSenderSetting.Originator ?? throw new InvalidOperationException("Originator cannot be null.");
        phoneNumber = phoneNumber.Trim();

        if (phoneNumber.StartsWith("+"))
        {
            phoneNumber = phoneNumber[1..];
        }

        if (!phoneNumber.StartsWith("374"))
        {
            phoneNumber = "374" + phoneNumber;
        }

        try
        {
            var requestUrl = $"{senderUrl}?destAddr={Uri.EscapeDataString(phoneNumber)}&sourceAddr={Uri.EscapeDataString(originator)}&message={Uri.EscapeDataString(message)}";
            
            using var request = new HttpRequestMessage(HttpMethod.Get, requestUrl);
            var authenticationString = $"{login}:{password}";
            var base64EncodedAuthenticationString = Convert.ToBase64String(Encoding.ASCII.GetBytes(authenticationString));
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", base64EncodedAuthenticationString);

            HttpResponseMessage response = await _httpClient.SendAsync(request);
            string responseContent = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Log.Logger.Error($"SMS sending failed. URL: {senderUrl}, StatusCode: {response.StatusCode}, Response: {responseContent}");
                return new SmsSendResult { Success = false, ErrorMessage = $"HTTP Error: {response.StatusCode}" };
            }

            var responseObj = JsonConvert.DeserializeObject<SmsApiResponse>(responseContent);
            if (responseObj == null || !responseObj.MessageId.HasValue)
            {
                Log.Logger.Error($"SMS API returned an error. URL: {senderUrl}, ErrorCode: {responseObj?.ErrorCode}, ErrorMessage: {responseObj?.ErrorMessage}");
                return new SmsSendResult 
                { 
                    Success = false, 
                    ErrorMessage = responseObj?.ErrorMessage ?? "Unknown response format" 
                };
            }

            return new SmsSendResult { Success = true, MessageId = responseObj.MessageId };
        }
        catch (Exception ex)
        {
            Log.Logger.Error(ex, $"Error sending SMS. URL: {senderUrl}");
            return new SmsSendResult { Success = false, ErrorMessage = ex.Message };
        }
    }

    public async Task<SmsStatusResponse> GetMessageStatus(long messageId)
    {
        if (_settings.SmsSenderSetting.TestMode)
        {
            return new SmsStatusResponse { MessageId = messageId.ToString(), MessageStatus = "DELIVERED" };
        }

        string statusUrl = _settings.SmsSenderSetting.StatusUrl ?? throw new InvalidOperationException("StatusUrl cannot be null.");
        string login = _settings.SmsSenderSetting.Login ?? throw new InvalidOperationException("Login cannot be null.");
        string password = _settings.SmsSenderSetting.Password ?? throw new InvalidOperationException("Password cannot be null.");

        try
        {
            var requestUrl = $"{statusUrl}?messageId={messageId}";
            
            using var request = new HttpRequestMessage(HttpMethod.Get, requestUrl);
            var authenticationString = $"{login}:{password}";
            var base64EncodedAuthenticationString = Convert.ToBase64String(Encoding.ASCII.GetBytes(authenticationString));
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", base64EncodedAuthenticationString);

            HttpResponseMessage response = await _httpClient.SendAsync(request);
            string responseContent = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Log.Logger.Error($"SMS status check failed. URL: {statusUrl}, StatusCode: {response.StatusCode}, Response: {responseContent}");
                return new SmsStatusResponse { ErrorMessage = $"HTTP Error: {response.StatusCode}" };
            }

            return JsonConvert.DeserializeObject<SmsStatusResponse>(responseContent) ?? new SmsStatusResponse { ErrorMessage = "Empty response" };
        }
        catch (Exception ex)
        {
            Log.Logger.Error(ex, $"Error checking SMS status. URL: {statusUrl}");
            return new SmsStatusResponse { ErrorMessage = ex.Message };
        }
    }

    public string GenerateVerificationCode()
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

    public string HashVerificationCode(string verificationCode)
    {
        if (string.IsNullOrEmpty(verificationCode))
            throw new ArgumentException("Temporary code must not be empty", nameof(verificationCode));
        if (string.IsNullOrEmpty(_settings.SmsSenderSetting.VerificationCodeHashKey))
            throw new ArgumentException("Key must not be empty");

        byte[] keyBytes = Encoding.UTF8.GetBytes(_settings.SmsSenderSetting.VerificationCodeHashKey);

        using var hmac = new HMACSHA256(keyBytes);
        byte[] verificationCodeBytes = Encoding.UTF8.GetBytes(verificationCode);
        byte[] hashBytes = hmac.ComputeHash(verificationCodeBytes);

        return BitConverter.ToString(hashBytes).Replace("-", "").ToLowerInvariant();
    }

    private class SmsApiResponse
    {
        public long? MessageId { get; set; }
        public int? ErrorCode { get; set; }
        public string ErrorMessage { get; set; }
    }
}

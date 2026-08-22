namespace TemperatureMonitor.Domain;

/// <summary>センサー読み取りの成否と結果を表します。</summary>
public readonly record struct ReadResult(bool IsSuccess, double TemperatureCelsius, string ErrorMessage)
{
    /// <summary>成功した読み取り結果を作成します。</summary>
    /// <param name="tempC">摂氏温度です。</param>
    public static ReadResult Ok(double tempC) => new(true, tempC, string.Empty);

    /// <summary>失敗した読み取り結果を作成します。</summary>
    /// <param name="message">失敗理由です。</param>
    public static ReadResult Fail(string message) => new(false, double.NaN, message);
}

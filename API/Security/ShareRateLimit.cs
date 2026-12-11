namespace API.Security;

// Policy rate limit cho endpoint public khach tai media (theo IP)
public static class ShareRateLimit
{
    // Anh: trang web + nut tai + vai lan F5
    public const string Photo = "photo-share";
    // Video / clip goc: trinh duyet gui nhieu request Range khi phat/tua nen cho rong hon
    public const string Video = "video-share";
    // Trang phien chup + tai zip (zip nang nen giu thap)
    public const string Session = "session-share";
}

// Policy rate limit cho endpoint xac thuc cong khai (theo IP)
public static class AuthRateLimit
{
    // Quen mat khau + dat lai mat khau: 10 request/phut
    public const string PasswordReset = "password-reset";
}

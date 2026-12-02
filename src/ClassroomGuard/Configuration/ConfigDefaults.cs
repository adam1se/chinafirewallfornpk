namespace ClassroomGuard.Configuration;

public static class ConfigDefaults
{
    public const string Json = """
{
  "pollIntervalMs": 1000,
  "rules": [
    { "type": "imageName", "value": "steam.exe" },
    { "type": "imageName", "value": "steamwebhelper.exe" },
    { "type": "imageName", "value": "steamservice.exe" },
    { "type": "imageName", "value": "SteamSetup.exe" },
    { "type": "imageName", "value": "yandex.exe" },
    { "type": "imageName", "value": "YandexPackSetup.exe" },
    { "type": "imageName", "value": "browser.exe", "pathContains": "\\Yandex\\" }
  ],
  "blockedDomains": [
    "client-download.steampowered.com",
    "media.steampowered.com",
    "steamcdn-a.akamaihd.net",
    "downloader.yandex.ru",
    "download.cdn.yandex.net",
    "browser.yandex.ru"
  ]
}
""";
}

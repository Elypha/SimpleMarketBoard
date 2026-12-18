using System.IO;
using Dalamud.Interface.GameFonts;
using Dalamud.Interface.ManagedFontAtlas;
using Dalamud.Interface.Style;
using Lumina.Excel;
using Lumina.Excel.Sheets;
using Miosuke.UiHelper;

namespace SimpleMarketBoard.Assets;

public static class Data
{
    public static readonly ExcelSheet<Item> ItemSheet = Service.Data.GetExcelSheet<Item>()!;
    public static readonly ExcelSheet<World> WorldSheet = Service.Data.GetExcelSheet<World>()!;
    public static readonly ExcelSheet<WorldDCGroupType> WorldDcGroupTypeSheet = Service.Data.GetExcelSheet<WorldDCGroupType>()!;

    public static readonly StyleModel DefaultTheme = StyleModel.Deserialize("DS1H4sIAAAAAAAACq1XS3PbOAz+LzpnMnpQlORbE2+bQ7uTadLpbm+MzdiqFcsry27TTP97CZIgIcr2etLqIojChzdB8CUS0SS5jC+ih2jyEv0TTTh8/KvfPy+iWTRhsDCPJjG8peWKLVd8mSuuRyXjIlrY5aWVWNtv8WCJrxbMLDjTKlbRJIWFxnI9BYYYrnWAZXq1DVZTvboZGQmr/6nf2q5O2ad/bS2wVwtKy0W0s6bs7Y9v9vu7lfXsBOfE+x8H1Qlhl7OBH7NW+fkS3cvvvf2f2P/6/cW+P+u34gfGab0VD42cj7VrgH47wOd6PW+/XS28UUXJsiQrEES+NZh8KyHxZZlmeVoxJep6WTdzKgklINIiQO1tu9ltKG+JzCVyl5Zdy75qu7nsHDvLLDsQxCcTYcN8txTKs7OseduJJ0msSSvLDITmBsLIZ57/pt3LjsaZYaAZWsUsjKDezPp67zcGRxBHEEcQLyCjdd9Q25Kk4KyIuUX5T431n8baEtKTeTGB8qxicVGlGMw85knpjGdVnFTc5WEk67ptGrHZkgC8TtwHud5diY76iDEBwvjFSM3ezTql+mEAOZVex/+ug+aCxiYWAoTGADFWAqAw0wyxQBjvjmKDkOcIBcIUCYVeL+Vs9UF0KwcoMdVAaAAQXldTq2IfeHa0DkNEWIoFlmKBpVgQ3NWu71tsrPFlgY4AobmBcNVuuMPAZVWa5LxERdA5kgS3PE8LZoMB2z6PqzL2osLSZbrWsW8wBH8hxTUWdSMF7SM5bnQgDBI3epY49tE+P9hPVV4cIgwsxhUdpdmQG9GJvj23uTn+14fWdnBGpY0awyvy9FFu6x/yXVf7E7XAAANhigQDnOYDSOhOgZkFwiBL2hc98k+Yfk+2T4rxB8J0f6ykkhve34g9tOe8MmJebflAyqf1Yzvb0T4ccwxeonquelBIwspYPW5jFCkLZAQmJVlu8SYiXIvDOmYp7SvTdraq14vbTu5r6Q/elId7DMQZNzzqr6dN/0yPYNSIKSCKbpu2f1+v5dZvMOxFQJhwJYcAw7zhKEV2WpYHsJt627cLdXI7Xa6iByfNAcQxZRi9wdwGE5vpHfQcRF1AjMKgMXbW6bt2vTh1tOWHge/rxbI/Vfkj3MfhtHji2PXsb5r/m16hZu34eicbOeslnSRPlFAGXWTaicW0azf3olvIY6q8cbBv/hb7G+V7M/T/mB7jv8KYcVnVawg+7lgRIKf1E3ENdxbuUPQrhcGonYvG4M4DqWDA3UeNmdEkks3zZikidRkzdwgxKsRhXIyPvg0WQZ3TUUDd887gOu8GIs+62Dx6593JoCkTAHs2GN7FyNMixoRSmctRGfMDmusRl+ummX4IL15ZQSPMIOxEpFdH65Q21cZLDENdcRpG36BQqRu8CZcf39T0dHB7GD68KXunWWZCOAyOP+k5/DfNI3YWDoKjbtRBWvIY+xOV6Seh0s2+6l6BjT2nqfZHQOkOKUyPlm45Fatqxmr15y+4vrSZwxAAAA==")!;

    public sealed class UiFonts : IDisposable
    {
        private const float ConfigBodySize = 17f;

        private float bodySize;
        private float titleSize;
        private bool useExtendedCjk;
        private IFontHandle? pendingBody;
        private IFontHandle? pendingTitle;

        public IFontHandle Body { get; private set; }
        public IFontHandle Title { get; private set; }
        public IFontHandle ConfigBody { get; }

        public UiFonts(float bodySize, float titleSize, bool useExtendedCjk = false)
        {
            this.bodySize = Math.Max(6f, bodySize);
            this.titleSize = Math.Max(6f, titleSize);
            this.useExtendedCjk = useExtendedCjk;

            using var _ = Service.PluginInterface.UiBuilder.FontAtlas.SuppressAutoRebuild();
            Body = CreateBody(this.bodySize, this.useExtendedCjk);
            Title = CreateTitle(this.titleSize, this.useExtendedCjk);
            ConfigBody = CreateNotoSans(ConfigBodySize, HelpWindow.RequiredIcons);
        }

        public void Apply(float newBodySize, float newTitleSize, bool newUseExtendedCjk)
        {
            PromoteReady();
            newBodySize = Math.Max(6f, newBodySize);
            newTitleSize = Math.Max(6f, newTitleSize);
            var modeChanged = newUseExtendedCjk != useExtendedCjk;
            var bodyChanged = modeChanged || MathF.Abs(newBodySize - bodySize) > 0.01f;
            var titleChanged = modeChanged || MathF.Abs(newTitleSize - titleSize) > 0.01f;
            if (!bodyChanged && !titleChanged) return;

            useExtendedCjk = newUseExtendedCjk;

            // keep old handles live while the atlas rebuilds asynchronously
            using var _ = Service.PluginInterface.UiBuilder.FontAtlas.SuppressAutoRebuild();
            if (bodyChanged)
            {
                pendingBody?.Dispose();
                bodySize = newBodySize;
                pendingBody = CreateBody(bodySize, useExtendedCjk);
            }

            if (titleChanged)
            {
                pendingTitle?.Dispose();
                titleSize = newTitleSize;
                pendingTitle = CreateTitle(titleSize, useExtendedCjk);
            }
        }

        public void PromoteReady()
        {
            if (pendingBody is null && pendingTitle is null) return;
            if (pendingBody is { Available: false } || pendingTitle is { Available: false }) return;

            if (pendingBody is not null)
            {
                Body.Dispose();
                Body = pendingBody;
                pendingBody = null;
            }

            if (pendingTitle is not null)
            {
                Title.Dispose();
                Title = pendingTitle;
                pendingTitle = null;
            }
        }

        public void Dispose()
        {
            pendingBody?.Dispose();
            pendingTitle?.Dispose();
            Body.Dispose();
            Title.Dispose();
            ConfigBody.Dispose();
        }

        private static IFontHandle CreateBody(float size, bool extendedCjk) =>
            extendedCjk ? Fonts.CreateNotoSansCjk(size) : CreateNotoSans(size);

        private static IFontHandle CreateTitle(float size, bool extendedCjk) =>
            extendedCjk ? Fonts.CreateNotoSansCjk(size) : CreateAxis(size);

        private static IFontHandle CreateAxis(float size) =>
            Service.PluginInterface.UiBuilder.FontAtlas.NewGameFontHandle(new GameFontStyle(GameFontFamily.Axis, size));

        private static IFontHandle CreateNotoSans(float size, ReadOnlySpan<char> icons = default)
        {
            var iconCopy = icons.IsEmpty ? null : icons.ToArray();
            return Service.PluginInterface.UiBuilder.FontAtlas.NewDelegateFontHandle(toolkit =>
            {
                toolkit.OnPreBuild(preBuild =>
                {
                    var assetDir = Path.Combine(Service.PluginInterface.DalamudAssetDirectory.FullName, "UIRes");
                    var fontJpPath = Path.Combine(assetDir, "NotoSansCJKjp-Medium.otf");
                    var fontScPath = Path.Combine(assetDir, "NotoSansCJKsc-Medium.otf");
                    var fontPath = File.Exists(fontJpPath) ? fontJpPath
                        : File.Exists(fontScPath) ? fontScPath
                        : Path.Combine(assetDir, "NotoSans-Medium.otf");
                    var font = preBuild.AddFontFromFile(fontPath, new() { SizePx = size });
                    if (iconCopy is not null) Fonts.AddIcons(preBuild, font, size, iconCopy);
                    preBuild.Font = font;
                });
            });
        }
    }
}

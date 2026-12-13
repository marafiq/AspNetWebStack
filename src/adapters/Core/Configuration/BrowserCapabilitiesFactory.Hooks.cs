// The 4.8 generated factory's per-definition hooks (one pair per node of the built-in .browser files), for code that
// overrides them in a class derived from BrowserCapabilitiesFactory. 4.8 called XxxProcessGateways right after node Xxx
// matched and XxxProcessBrowsers after its children were processed. Here the user agent is parsed first; then, for the
// matched browser ids in Browsers (root first), XxxProcessGateways is called, followed by XxxProcessBrowsers in reverse
// order (deepest first). Hooks of definitions this factory does not identify (gateways, devices) are never called.
#nullable disable

using System.Collections.Generic;
using System.Collections.Specialized;

namespace System.Web.Configuration;

public partial class BrowserCapabilitiesFactory
{
    protected virtual void BlackberryProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void ChromeProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void CpuProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void CrawlerProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void DefaultProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void DefaultDefaultProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void DefaultWmlProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void DefaultXhtmlmpProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void FirefoxProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void Firefox3ProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void Firefox35ProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void Firefox3plusProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void GenericdownlevelProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void IeProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void Ie10plusProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void Ie6plusProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void Ie6to9ProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void Ie7ProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void Ie8ProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void Ie9ProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void IebetaProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void IemobileProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void InternetexplorerProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void IpadProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void IphoneProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void IpodProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void MonoProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void MozillaProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void OSProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void OperaProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void Opera10ProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void Opera8plusProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void Opera8to9ProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void OperaminiProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void OperamobileProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void PixelsProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void PlatformProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void Platformmac68kProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void PlatformmacppcProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void PlatformunixProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void PlatformwebtvProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void Platformwin16ProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void Platformwin2000aProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void Platformwin2000bProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void Platformwin95ProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void Platformwin98ProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void PlatformwinceProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void PlatformwinntProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void PlatformwinxpProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void SafariProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void Safari3plusProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void Safari3to4ProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void Safari4ProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void UcbrowserProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void VoiceProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void WebkitProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void WebkitmobileProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void WinProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void Win16ProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void Win32ProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void WindowsphoneProcessBrowsers(bool ignoreApplicationBrowsers, NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }

    protected virtual void BlackberryProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void ChromeProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void CpuProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void CrawlerProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void DefaultProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void FirefoxProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void Firefox3ProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void Firefox35ProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void Firefox3plusProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void GenericdownlevelProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void IeProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void Ie10plusProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void Ie6plusProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void Ie6to9ProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void Ie7ProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void Ie8ProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void Ie9ProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void IebetaProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void IemobileProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void InternetexplorerProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void IpadProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void IphoneProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void IpodProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void MonoProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void MozillaProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void OSProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void OperaProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void Opera10ProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void Opera8plusProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void Opera8to9ProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void OperaminiProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void OperamobileProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void PixelsProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void PlatformProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void Platformmac68kProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void PlatformmacppcProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void PlatformunixProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void PlatformwebtvProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void Platformwin16ProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void Platformwin2000aProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void Platformwin2000bProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void Platformwin95ProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void Platformwin98ProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void PlatformwinceProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void PlatformwinntProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void PlatformwinxpProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void SafariProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void Safari3plusProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void Safari3to4ProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void Safari4ProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void UcbrowserProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void VoiceProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void WebkitProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void WebkitmobileProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void WinProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void Win16ProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void Win32ProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }
    protected virtual void WindowsphoneProcessGateways(NameValueCollection headers, HttpBrowserCapabilities browserCaps) { }

    private void CallProcessHooks(NameValueCollection headers, HttpBrowserCapabilities browserCaps, IReadOnlyList<string> ids)
    {
        foreach (var id in ids)
        {
            switch (id.ToLowerInvariant())
            {
                case "blackberry": BlackberryProcessGateways(headers, browserCaps); break;
                case "chrome": ChromeProcessGateways(headers, browserCaps); break;
                case "cpu": CpuProcessGateways(headers, browserCaps); break;
                case "crawler": CrawlerProcessGateways(headers, browserCaps); break;
                case "default": DefaultProcessGateways(headers, browserCaps); break;
                case "firefox": FirefoxProcessGateways(headers, browserCaps); break;
                case "firefox3": Firefox3ProcessGateways(headers, browserCaps); break;
                case "firefox35": Firefox35ProcessGateways(headers, browserCaps); break;
                case "firefox3plus": Firefox3plusProcessGateways(headers, browserCaps); break;
                case "genericdownlevel": GenericdownlevelProcessGateways(headers, browserCaps); break;
                case "ie": IeProcessGateways(headers, browserCaps); break;
                case "ie10plus": Ie10plusProcessGateways(headers, browserCaps); break;
                case "ie6plus": Ie6plusProcessGateways(headers, browserCaps); break;
                case "ie6to9": Ie6to9ProcessGateways(headers, browserCaps); break;
                case "ie7": Ie7ProcessGateways(headers, browserCaps); break;
                case "ie8": Ie8ProcessGateways(headers, browserCaps); break;
                case "ie9": Ie9ProcessGateways(headers, browserCaps); break;
                case "iebeta": IebetaProcessGateways(headers, browserCaps); break;
                case "iemobile": IemobileProcessGateways(headers, browserCaps); break;
                case "internetexplorer": InternetexplorerProcessGateways(headers, browserCaps); break;
                case "ipad": IpadProcessGateways(headers, browserCaps); break;
                case "iphone": IphoneProcessGateways(headers, browserCaps); break;
                case "ipod": IpodProcessGateways(headers, browserCaps); break;
                case "mono": MonoProcessGateways(headers, browserCaps); break;
                case "mozilla": MozillaProcessGateways(headers, browserCaps); break;
                case "os": OSProcessGateways(headers, browserCaps); break;
                case "opera": OperaProcessGateways(headers, browserCaps); break;
                case "opera10": Opera10ProcessGateways(headers, browserCaps); break;
                case "opera8plus": Opera8plusProcessGateways(headers, browserCaps); break;
                case "opera8to9": Opera8to9ProcessGateways(headers, browserCaps); break;
                case "operamini": OperaminiProcessGateways(headers, browserCaps); break;
                case "operamobile": OperamobileProcessGateways(headers, browserCaps); break;
                case "pixels": PixelsProcessGateways(headers, browserCaps); break;
                case "platform": PlatformProcessGateways(headers, browserCaps); break;
                case "platformmac68k": Platformmac68kProcessGateways(headers, browserCaps); break;
                case "platformmacppc": PlatformmacppcProcessGateways(headers, browserCaps); break;
                case "platformunix": PlatformunixProcessGateways(headers, browserCaps); break;
                case "platformwebtv": PlatformwebtvProcessGateways(headers, browserCaps); break;
                case "platformwin16": Platformwin16ProcessGateways(headers, browserCaps); break;
                case "platformwin2000a": Platformwin2000aProcessGateways(headers, browserCaps); break;
                case "platformwin2000b": Platformwin2000bProcessGateways(headers, browserCaps); break;
                case "platformwin95": Platformwin95ProcessGateways(headers, browserCaps); break;
                case "platformwin98": Platformwin98ProcessGateways(headers, browserCaps); break;
                case "platformwince": PlatformwinceProcessGateways(headers, browserCaps); break;
                case "platformwinnt": PlatformwinntProcessGateways(headers, browserCaps); break;
                case "platformwinxp": PlatformwinxpProcessGateways(headers, browserCaps); break;
                case "safari": SafariProcessGateways(headers, browserCaps); break;
                case "safari3plus": Safari3plusProcessGateways(headers, browserCaps); break;
                case "safari3to4": Safari3to4ProcessGateways(headers, browserCaps); break;
                case "safari4": Safari4ProcessGateways(headers, browserCaps); break;
                case "ucbrowser": UcbrowserProcessGateways(headers, browserCaps); break;
                case "voice": VoiceProcessGateways(headers, browserCaps); break;
                case "webkit": WebkitProcessGateways(headers, browserCaps); break;
                case "webkitmobile": WebkitmobileProcessGateways(headers, browserCaps); break;
                case "win": WinProcessGateways(headers, browserCaps); break;
                case "win16": Win16ProcessGateways(headers, browserCaps); break;
                case "win32": Win32ProcessGateways(headers, browserCaps); break;
                case "windowsphone": WindowsphoneProcessGateways(headers, browserCaps); break;
            }
        }
        for (int i = ids.Count - 1; i >= 0; i--)
        {
            switch (ids[i].ToLowerInvariant())
            {
                case "blackberry": BlackberryProcessBrowsers(false, headers, browserCaps); break;
                case "chrome": ChromeProcessBrowsers(false, headers, browserCaps); break;
                case "cpu": CpuProcessBrowsers(false, headers, browserCaps); break;
                case "crawler": CrawlerProcessBrowsers(false, headers, browserCaps); break;
                case "default": DefaultProcessBrowsers(false, headers, browserCaps); break;
                case "defaultdefault": DefaultDefaultProcessBrowsers(false, headers, browserCaps); break;
                case "defaultwml": DefaultWmlProcessBrowsers(false, headers, browserCaps); break;
                case "defaultxhtmlmp": DefaultXhtmlmpProcessBrowsers(false, headers, browserCaps); break;
                case "firefox": FirefoxProcessBrowsers(false, headers, browserCaps); break;
                case "firefox3": Firefox3ProcessBrowsers(false, headers, browserCaps); break;
                case "firefox35": Firefox35ProcessBrowsers(false, headers, browserCaps); break;
                case "firefox3plus": Firefox3plusProcessBrowsers(false, headers, browserCaps); break;
                case "genericdownlevel": GenericdownlevelProcessBrowsers(false, headers, browserCaps); break;
                case "ie": IeProcessBrowsers(false, headers, browserCaps); break;
                case "ie10plus": Ie10plusProcessBrowsers(false, headers, browserCaps); break;
                case "ie6plus": Ie6plusProcessBrowsers(false, headers, browserCaps); break;
                case "ie6to9": Ie6to9ProcessBrowsers(false, headers, browserCaps); break;
                case "ie7": Ie7ProcessBrowsers(false, headers, browserCaps); break;
                case "ie8": Ie8ProcessBrowsers(false, headers, browserCaps); break;
                case "ie9": Ie9ProcessBrowsers(false, headers, browserCaps); break;
                case "iebeta": IebetaProcessBrowsers(false, headers, browserCaps); break;
                case "iemobile": IemobileProcessBrowsers(false, headers, browserCaps); break;
                case "internetexplorer": InternetexplorerProcessBrowsers(false, headers, browserCaps); break;
                case "ipad": IpadProcessBrowsers(false, headers, browserCaps); break;
                case "iphone": IphoneProcessBrowsers(false, headers, browserCaps); break;
                case "ipod": IpodProcessBrowsers(false, headers, browserCaps); break;
                case "mono": MonoProcessBrowsers(false, headers, browserCaps); break;
                case "mozilla": MozillaProcessBrowsers(false, headers, browserCaps); break;
                case "os": OSProcessBrowsers(false, headers, browserCaps); break;
                case "opera": OperaProcessBrowsers(false, headers, browserCaps); break;
                case "opera10": Opera10ProcessBrowsers(false, headers, browserCaps); break;
                case "opera8plus": Opera8plusProcessBrowsers(false, headers, browserCaps); break;
                case "opera8to9": Opera8to9ProcessBrowsers(false, headers, browserCaps); break;
                case "operamini": OperaminiProcessBrowsers(false, headers, browserCaps); break;
                case "operamobile": OperamobileProcessBrowsers(false, headers, browserCaps); break;
                case "pixels": PixelsProcessBrowsers(false, headers, browserCaps); break;
                case "platform": PlatformProcessBrowsers(false, headers, browserCaps); break;
                case "platformmac68k": Platformmac68kProcessBrowsers(false, headers, browserCaps); break;
                case "platformmacppc": PlatformmacppcProcessBrowsers(false, headers, browserCaps); break;
                case "platformunix": PlatformunixProcessBrowsers(false, headers, browserCaps); break;
                case "platformwebtv": PlatformwebtvProcessBrowsers(false, headers, browserCaps); break;
                case "platformwin16": Platformwin16ProcessBrowsers(false, headers, browserCaps); break;
                case "platformwin2000a": Platformwin2000aProcessBrowsers(false, headers, browserCaps); break;
                case "platformwin2000b": Platformwin2000bProcessBrowsers(false, headers, browserCaps); break;
                case "platformwin95": Platformwin95ProcessBrowsers(false, headers, browserCaps); break;
                case "platformwin98": Platformwin98ProcessBrowsers(false, headers, browserCaps); break;
                case "platformwince": PlatformwinceProcessBrowsers(false, headers, browserCaps); break;
                case "platformwinnt": PlatformwinntProcessBrowsers(false, headers, browserCaps); break;
                case "platformwinxp": PlatformwinxpProcessBrowsers(false, headers, browserCaps); break;
                case "safari": SafariProcessBrowsers(false, headers, browserCaps); break;
                case "safari3plus": Safari3plusProcessBrowsers(false, headers, browserCaps); break;
                case "safari3to4": Safari3to4ProcessBrowsers(false, headers, browserCaps); break;
                case "safari4": Safari4ProcessBrowsers(false, headers, browserCaps); break;
                case "ucbrowser": UcbrowserProcessBrowsers(false, headers, browserCaps); break;
                case "voice": VoiceProcessBrowsers(false, headers, browserCaps); break;
                case "webkit": WebkitProcessBrowsers(false, headers, browserCaps); break;
                case "webkitmobile": WebkitmobileProcessBrowsers(false, headers, browserCaps); break;
                case "win": WinProcessBrowsers(false, headers, browserCaps); break;
                case "win16": Win16ProcessBrowsers(false, headers, browserCaps); break;
                case "win32": Win32ProcessBrowsers(false, headers, browserCaps); break;
                case "windowsphone": WindowsphoneProcessBrowsers(false, headers, browserCaps); break;
            }
        }
    }
}

#!/bin/bash
# End-to-end checks against the unchanged MVC 5 sample running on .NET 10. Prints PASS/FAIL per check.
B=http://127.0.0.1:5080; J=$(mktemp); pass=0; fail=0
check() { if eval "$2"; then echo "PASS $1"; pass=$((pass+1)); else echo "FAIL $1"; fail=$((fail+1)); fi; }
H=$(curl -s -c $J $B/)
check "home page renders with layout" '[[ "$H" == *"<title>Home - Contoso</title>"* && "$H" == *"Hello from MVC 5.3, Ada"* ]]'
check "no byte-order mark before <!DOCTYPE" '[[ "$H" == "<!DOCTYPE"* ]]'
check "child action (Html.Action)" '[[ "$H" == *"Child action at 2026-12-13 09:30"* ]]'
check "Ajax.BeginForm emits unobtrusive attributes" '[[ "$H" == *"data-ajax=\"true\" data-ajax-method=\"POST\""* ]]'
check "unobtrusive validation attributes" '[[ "$H" == *"data-val-required=\"Name is required\""* ]]'
check "section rendered" '[[ "$H" == *"window.contosoReady = true"* ]]'
check "route links" '[[ "$H" == *"href=\"/products/42\""* ]]'
TOK=$(echo "$H" | grep -o '__RequestVerificationToken" type="hidden" value="[^"]*' | sed 's/.*value="//')
G=$(curl -s -b $J -X POST -H "X-Requested-With: XMLHttpRequest" --data-urlencode "__RequestVerificationToken=$TOK" --data-urlencode "Name=Grace" --data-urlencode "Age=85" $B/Home/Greet)
check "Ajax POST with anti-forgery token returns partial" '[[ "$G" == *"Grace"* && "$G" != *"<html"* ]]'
E=$(curl -s -b $J -X POST --data-urlencode "__RequestVerificationToken=$TOK" --data-urlencode "Name=" --data-urlencode "Age=500" $B/Home/Greet)
check "model validation errors come back" '[[ "$E" == *"Name is required"* ]]'
C=$(curl -s -o /dev/null -w "%{http_code}" -X POST --data "Name=x&Age=3" $B/Home/Greet)
check "POST without anti-forgery token is rejected" '[[ "$C" == "500" || "$C" == "400" ]]'
D=$(curl -s -D - $B/Home/Data?count=2)
check "JSON result" '[[ "$D" == *"application/json"* && "$D" == *"{\"count\":2,\"items\":[{\"Id\":0,\"Name\":\"Item 0\"},{\"Id\":1,\"Name\":\"Item 1\"}]}"* ]]'
R=$(curl -s -o /dev/null -w "%{http_code} %{redirect_url}" $B/Home/Go)
check "RedirectToAction" '[[ "$R" == "302 http://127.0.0.1:5080/products/7" ]]'
P=$(curl -s $B/products/42)
check "route constraint + Url.Action/RouteUrl" '[[ "$P" == *"Product 42, link back: /, self: /products/43"* ]]'
X=$(curl -s -o /dev/null -w "%{http_code}" $B/products/abc)
check "route constraint rejects non-number (404)" '[[ "$X" == "404" ]]'
BO=$(curl -s -w " %{http_code}" $B/Home/Boom)
check "HandleError shows Error view with 500" '[[ "$BO" == *"Error in Home.Boom"* && "$BO" == *" 500" ]]'
N=$(curl -s -o /dev/null -w "%{http_code}" $B/Nope/Nothing)
check "unknown controller is 404" '[[ "$N" == "404" ]]'
S=$(curl -s -o /dev/null -w "%{http_code} %{content_type}" $B/Scripts/jquery.min.js)
check "static script served" '[[ "$S" == 200*javascript* ]]'
W=$(curl -s -o /dev/null -w "%{http_code}" $B/Web.config)
check "Web.config is not served" '[[ "$W" == "404" ]]'
V=$(curl -s -o /dev/null -w "%{http_code}" $B/Views/Home/Index.cshtml)
check "views are not served" '[[ "$V" == "404" ]]'
# Forms login, [Authorize], roles from the ticket, <location> folder rules, sign-out.
A=$(mktemp); Bb=$(mktemp)
L=$(curl -s -o /dev/null -w "%{http_code} %{redirect_url}" $B/Home/Secret)
check "[Authorize] sends anonymous users to loginUrl with ReturnUrl" '[[ "$L" == "302 http://127.0.0.1:5080/Account/Login?ReturnUrl=%2fHome%2fSecret" ]]'
L=$(curl -s -o /dev/null -w "%{http_code} %{redirect_url}" $B/Reports)
check "<location> deny users=? sends anonymous users to login" '[[ "$L" == "302 http://127.0.0.1:5080/Account/Login?ReturnUrl=%2fReports" ]]'
L=$(curl -s -c $A -o /dev/null -w "%{http_code} %{redirect_url}" -d "userName=ada&password=lovelace" "$B/Account/Login?returnUrl=%2FHome%2FSecret")
check "login issues the forms cookie and returns to ReturnUrl" '[[ "$L" == "302 http://127.0.0.1:5080/Home/Secret" ]] && grep -q ".ASPXAUTH" $A'
L=$(curl -s -b $A $B/Home/Secret)
check "signed-in user reaches [Authorize] action as a FormsIdentity" '[[ "$L" == "Secret for ada (Forms)" ]]'
L=$(curl -s -b $A $B/Reports)
check "signed-in user passes the <location> rule" '[[ "$L" == "Reports for ada" ]]'
L=$(curl -s -b $A $B/Home/Admin)
check "roles set in Application_PostAuthenticateRequest satisfy [Authorize(Roles)]" '[[ "$L" == "Admin area for ada" ]]'
curl -s -c $Bb -o /dev/null -d "userName=bob&password=builder" "$B/Account/Login"
L=$(curl -s -b $Bb -o /dev/null -w "%{http_code}" $B/Home/Admin)
check "user without the role is turned away from [Authorize(Roles)]" '[[ "$L" == "302" ]]'
L=$(curl -s -b $A -c $A -o /dev/null -w "%{http_code}" $B/Account/Logout; curl -s -b $A -o /dev/null -w " %{http_code}" $B/Home/Secret)
check "SignOut clears the cookie" '[[ "$L" == "302 302" ]]'
rm -f $A $Bb
# [OutputCache]: served from the server cache until it expires, per VaryByParam; a web.config cache profile.
O1=$(curl -s $B/Home/Cached?id=1); O2=$(curl -s -D /tmp/vh $B/Home/Cached?id=1); O3=$(curl -s $B/Home/Cached?id=2)
check "[OutputCache] serves the same response from the server cache" '[[ "$O1" == "Cached 1 at "* && "$O1" == "$O2" ]]'
check "[OutputCache] VaryByParam keeps a copy per id" '[[ "$O3" == "Cached 2 at "* && "$O3" != "$O1" ]]'
check "[OutputCache] sends 4.8 cache headers" 'grep -qi "^Cache-Control: public, max-age=" /tmp/vh && grep -qi "^Expires:" /tmp/vh && grep -qi "^Last-Modified:" /tmp/vh'
P1=$(curl -s $B/Home/Profiled); P2=$(curl -s -D /tmp/ph $B/Home/Profiled)
check "CacheProfile from <outputCacheSettings> caches on the server only" '[[ "$P1" == "$P2" ]] && grep -qi "^Cache-Control: no-cache" /tmp/ph'
# Request validation as in 4.8 (requestValidationMode 4.5): HTML is refused unless [AllowHtml] or [ValidateInput(false)].
RV=$(curl -s --data-urlencode "Title=Hi" --data-urlencode "Body=<b>bold</b>" $B/Home/Comment)
check "[AllowHtml] property accepts HTML" '[[ "$RV" == "Comment Hi | <b>bold</b>" ]]'
RV=$(curl -s -w " %{http_code}" --data-urlencode "Title=<script>x</script>" $B/Home/Comment)
check "HTML in a form field is refused with 4.8 message" '[[ "$RV" == *"A potentially dangerous Request.Form value was detected from the client (Title=&quot;&lt;script&gt;x&lt;/script&gt;&quot;)"* && "$RV" == *" 500" ]]'
RV=$(curl -s --data-urlencode "Title=<i>x</i>" $B/Home/RawComment)
check "[ValidateInput(false)] lets HTML through" '[[ "$RV" == "Raw <i>x</i>" ]]'
RV=$(curl -s "$B/Home/Search?q=%3Cscript%3E")
check "HTML in Request.QueryString is refused" '[[ "$RV" == *"A potentially dangerous Request.QueryString value"* ]]'
RV=$(curl -s -o /dev/null -w "%{http_code}" "$B/Home/a%3Cb")
check "dangerous character in the URL path is a 400" '[[ "$RV" == "400" ]]'
# Bundling with the real System.Web.Optimization 1.1.3 package (WebGrease minifier), loaded unchanged.
H=$(curl -s $B/); BU=$(echo "$H" | grep -o '/bundles/jquery?v=[^"]*'); CU=$(echo "$H" | grep -o '/Content/css?v=[^"]*')
check "Scripts.Render and Styles.Render emit one versioned tag each" '[[ -n "$BU" && -n "$CU" && $(echo "$H" | grep -c "<script src=") == 1 ]]'
BJ=$(curl -s -D /tmp/bh "$B$BU")
check "script bundle is minified, .min files chosen, jQuery first" '[[ "$BJ" == "!function(n,t){\"use strict\""* && "$BJ" == *"X-HTTP-Method-Override"* && "$BJ" != *"full build"* ]] && grep -qi "^Content-Type: text/javascript" /tmp/bh && grep -qi "^Vary: User-Agent" /tmp/bh'
BC=$(curl -s "$B$CU")
check "style bundle is minified CSS" '[[ "$BC" == "body{font-family:Segoe UI,sans-serif;margin:0}nav a{color:#369}" ]]'
BS=$(curl -s -o /dev/null -w "%{http_code}" -H "If-Modified-Since: $(date -u -d tomorrow "+%a, %d %b %Y %H:%M:%S GMT")" "$B$BU")
check "bundle answers 304 to a newer If-Modified-Since" '[[ "$BS" == "304" ]]'
# Windows behaviour on Linux: file names ignore case; IIS hidden folders are never served.
CI=$(curl -s -o /dev/null -w "%{http_code}" $B/scripts/JQUERY.MIN.JS; curl -s $B/HOME/INDEX | grep -c "Hello from MVC")
check "file and view names ignore case, as on Windows" '[[ "$CI" == "2001" ]]'
HS=$(curl -s -o /dev/null -w "%{http_code}" $B/bin/Contoso.dll; curl -s -o /dev/null -w " %{http_code}" $B/App_Data/x; curl -s -o /dev/null -w " %{http_code}" $B/Web.config)
check "bin, App_Data and web.config are never served" '[[ "$HS" == "404 404 404" ]]'
R1=$(curl -s $B/Home/Resource); R2=$(curl -s "$B/Home/Resource?culture=fr-CA")
check "global resource lookup with culture fallback" '[[ "$R1" == "Hello" && "$R2" == "Bonjour" ]]'
AH=$(curl -s -D - -o /dev/null $B/ | tr -d '\r')
check "global.asax Init() hooks an async BeginRequest handler" '[[ "$AH" == *"X-Async-BeginRequest: done"* ]]'
SM=$(curl -s $B/Home/Crumbs)
check "Web.sitemap breadcrumb through SiteMap.Provider" '[[ "$SM" == "Home > Resources | children: 2" ]]'
# Membership and roleManager with custom providers from web.config.
MC=$(mktemp); ML=$(curl -s -c $MC -d "userName=carol&password=curie" $B/Account/MemberLogin)
check "Membership.ValidateUser + GetUser through the web.config provider" '[[ "$ML" == "Signed in carol@example.org" ]]'
ME=$(curl -s -b $MC -c $MC $B/Home/Editors)
check "roleManager: RolePrincipal satisfies [Authorize(Roles)] and caches roles in a cookie" '[[ "$ME" == "Editors area for carol (RolePrincipal, roles: Editors)" ]] && grep -q ASPXROLES $MC'
MB=$(curl -s -o /dev/null -w "%{http_code} %{redirect_url}" -d "userName=carol&password=x" $B/Account/MemberLogin)
check "wrong password: 401 becomes the forms login redirect, as on 4.8" '[[ "$MB" == "302 http://127.0.0.1:5080/Account/Login?ReturnUrl=%2fAccount%2fMemberLogin" ]]'
rm -f $MC
# Platform features: InProc session with live objects, profile with a custom provider, typed config sections, tracing, web sockets.
SC=$(mktemp); S1=$(curl -s -c $SC -b $SC $B/Platform/Counter); S2=$(curl -s -c $SC -b $SC $B/Platform/Counter)
check "InProc session keeps any object across requests under ASP.NET_SessionId" '[[ "$S1" == "count 1 list 1" && "$S2" == "count 2 list 2" ]] && grep -q ASP.NET_SessionId $SC'
SF=$(curl -s -D - -o /dev/null $B/Content/site.css | tr -d '\r' | grep -ci "set-cookie")
check "no session cookie for requests whose handler needs no session" '[[ "$SF" == "0" ]]'
rm -f $SC; PC=$(mktemp); curl -s -c $PC -o /dev/null -d "userName=carol&password=curie" $B/Account/MemberLogin
P1=$(curl -s -b $PC $B/Platform/Profile); P2=$(curl -s -b $PC $B/Platform/Profile); rm -f $PC
# The profile store and its save counter live for the whole process, so on a rerun compare the two requests, not fixed numbers.
read -r C1 V1 _ S1 <<< "$P1"; read -r C2 V2 _ S2 <<< "$P2"
check "HttpContext.Profile with defaults, a custom provider and automatic save" '[[ "$C1" == blue && "$C2" == blue && $((V2 - V1)) -eq 1 && $((S2 - S1)) -eq 1 ]]'
CF=$(curl -s $B/Platform/Config)
check "typed web.config sections (httpRuntime, customErrors, authentication, pages)" '[[ "$CF" == "4096 110 On ~/Account/Login System" ]]'
curl -s -o /dev/null $B/Platform/Traced; TR=$(curl -s $B/Platform/LastTrace)
check "Trace.Write/Warn records and TraceFinished" '[[ "$TR" == "records 2" ]]'
WS=$(node -e 'const w=new WebSocket("ws://127.0.0.1:5080/Platform/Socket");w.onopen=()=>w.send("hi");w.onmessage=e=>{console.log(e.data);w.close();process.exit(0)};setTimeout(()=>process.exit(1),5000)' 2>&1)
check "HttpContext.AcceptWebSocketRequest echoes over a web socket" '[[ "$WS" == "echo hi" ]]'
D1=$(curl -s $B/Platform/DbResource); D2=$(curl -s "$B/Platform/DbResource?culture=fr-CA")
check "<globalization resourceProviderFactoryType> serves GetGlobalResourceObject" '[[ "$D1" == "Hello from the DB" && "$D2" == "Bonjour de la DB" ]]'
FE=$(curl -s -o /dev/null -w "%{http_code}" $B/Platform/FailEarly); FM=$(curl -s $B/Platform/LastAppError); FC=$(curl -s "$B/Platform/FailEarly?clear=1")
check "error in a global.asax request event: Application_Error, then the 500 page; Server.ClearError() handles it" '[[ "$FE" == "500" && "$FM" == "failed in BeginRequest" && "$FC" == "handled" ]]'
HM=$(curl -s $B/Platform/Health)
check "<healthMonitoring>: app start (1001), request error (3005) and a custom WebBaseEvent.Raise() reach the provider" '[[ "$HM" == "1001,3005,100007" ]]'
TA=$(curl -s $B/trace.axd | grep -c "Requests to this Application")
check "trace.axd lists traced requests" '[[ "$TA" -ge 1 ]]'
CT1=$(curl -s -D - -o /dev/null $B/ | tr -d '\r' | grep -i '^content-type:'); CT2=$(curl -s -D - -o /dev/null "$B/Home/Data?count=1" | tr -d '\r' | grep -i '^content-type:')
check "4.8 Content-Type defaults: views text/html, JSON application/json, both with charset=utf-8" '[[ "$CT1" == "Content-Type: text/html; charset=utf-8" && "$CT2" == "Content-Type: application/json; charset=utf-8" ]]'
NV=$(curl -s -H "X-Probe: hdr" -d "a=1&b=2&b=3" "$B/Platform/Collections?q=z")
check "Request.Form/QueryString/Headers/Params by index, Keys and NameValueCollection copies, as 4.8" '[[ "$NV" == "a,b b=2,3 hdr q=z 2,3 True" ]]'
FL=$(curl -s -o /tmp/fl.txt -w "%{time_starttransfer}" $B/Platform/Flushed); FB=$(cat /tmp/fl.txt)
check "Response.Flush() sends the first part before the action finishes" '[[ "$FB" == "first second" ]] && awk "BEGIN{exit !($FL < 1.2)}"'
UB=$(curl -s -w " %{http_code}" $B/Platform/Unbuffered)
check "BufferOutput=false streams the writes" '[[ "$UB" == "streamed output 200" ]]'
PI=$(curl -s $B/probe.axd/extra/1)
check "app-registered handler gets FilePath and PathInfo split as IIS" '[[ "$PI" == "/probe.axd|/extra/1" ]]'
echo "$pass passed, $fail failed"; rm -f $J; [ "$fail" = 0 ] && [ "$pass" -gt 0 ]

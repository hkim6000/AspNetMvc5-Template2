# AspNetMvc52 - ASP.NET MVC 5 Application Template

An application architecture template for ASP.NET MVC 5 on .NET Framework 4.8 (Visual Studio, IIS / IIS Express).

## Data flow

```
cshtml (fetch)  ->  Area controller (AreaBase)  ->  Area class (Areas/<Area>/Classes)
                <-  JSON { ok, data, msg }      <-  typed result
```

The controller calls the class method directly. There is no internal HTTP call, no reflection and no payload encryption, so every call is checked when the project compiles.

Template 1 (AspNetMvc5) used: cshtml -> controller -> request -> response -> class.

## Folders

| Folder / file | What it holds |
|---|---|
| `Areas/<Area>/Controllers` | The area controller, inherits `AreaBase` |
| `Areas/<Area>/Classes` | The area class (business logic and data access) and its result models |
| `Areas/<Area>/Views/<Area>` | The area page (partial view with its own `<style>` and `<script>`) |
| `Controllers/AreaBase.cs` | Base controller for every signed-in page |
| `Controllers/HomeController.cs` | `HomeController` + `Home` class (menu and area access list) |
| `Controllers/LoginController.cs` | `LoginController` + `Login` class (user check) |
| `Utils/AppAcross.cs` | One integrated class: app name, JSON result, sign-in cookie, current user, `AppAuthorize`, `AppError`, `UserTicketData` |
| `Utils/SqlData.cs`, `Utils/OraData.cs` | SQL Server and Oracle data access |
| `Scripts/layout.js` | Tab loader and `App.post()` helper (plain JavaScript, no jQuery) |

## AreaBase

```csharp
[AppAuthorize]
public abstract class AreaBase : Controller
```

Every signed-in controller inherits it (`HomeController` and all area controllers):

- `[AppAuthorize]` - sign-in check, plus area access check: the requested area must be in the user's page list (`Home.PageList(user)`), the same list that builds the menu. No role is hard-coded on any controller.
  - Not signed in: page request -> `~/Login`; fetch call -> 401 JSON, and `layout.js` goes to the login page.
  - Signed in but the area is not in the user's list: page request -> home; fetch call -> 403 `{ ok: false, msg: "Not allowed." }`.
- `CurrentUser` - the signed-in user (`AppAcross.UserTicketData`)
- `Ok(data)` / `Fail(msg)` - JSON result `{ ok, data, msg }`
- POST requests are checked with the anti-forgery token that `App.post()` sends in the `RequestVerificationToken` header

`LoginController` does not inherit `AreaBase`, so the login page is open.

`AppError` (global filter) - an error in a fetch call returns `{ ok: false, msg }`. The real message is shown only when `debug="true"`.

## Page list and access

`Controllers/HomeController.cs` -> `Home.PageList(user)` builds the user's pages. In the template the list is in code (Sales for everyone, Users for the Admin role). In a real application, load it from your page and permission tables. The menu and `AppAuthorize` both read it, so a page that is not on the menu cannot be opened by URL either.

## Sign-in cookie per site

One browser can be signed in to several copies of the same application at the same time:

```
http://www.domain.com/siteA   ->  cookie .ServiceNet_siteA
http://www.domain.com/siteB   ->  cookie .ServiceNet_siteB
```

The cookie name is built when the application starts: `.` + assembly name + `_` + IIS application folder (no folder at the root: `.AspNetMvc52`). Nothing needs to be edited per site. Signing out of siteA does not sign out siteB.

`Web.config` uses `<authentication mode="None" />` because forms authentication only accepts a fixed cookie name. `AppAcross` writes and reads the cookie itself, with a `FormsAuthenticationTicket` encrypted by `FormsAuthentication.Encrypt` (machine key). The cookie is HttpOnly, SameSite=Lax, and Secure on HTTPS. "Remember me" keeps it for 14 days; otherwise it ends after 30 minutes without activity.

When the application runs on more than one server (web farm), set the same `<machineKey>` in `Web.config` on every server.

## Sign in

`Controllers/LoginController.cs` -> `Login.Check(username, password)` is a stub with one demo user (`admin` / `1234`). Replace it with a real user check before you use the application. Store password hashes, not passwords.

## Add an area

1. Visual Studio: right-click the project -> Add -> Area -> name it (e.g. `Orders`), then add a `Classes` folder in it.
2. `Areas/Orders/Controllers/OrdersController.cs`:

```csharp
using System.Threading.Tasks;
using System.Web.Mvc;
using AspNetMvc52.Controllers;

namespace AspNetMvc52.Areas.Orders.Controllers
{
    public class OrdersController : AreaBase
    {
        [HttpGet]
        public ActionResult Index()
        {
            return PartialView();
        }

        [HttpPost]
        public async Task<ActionResult> GetList(string status)
        {
            Classes.Orders orders = new Classes.Orders(CurrentUser);
            return Ok(await orders.GetList(status));
        }
    }
}
```

3. `Areas/Orders/Classes/Orders.cs`:

```csharp
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using System.Data.SqlClient;
using AspNetMvc52.Utils;
using static AspNetMvc52.Utils.AppAcross;

namespace AspNetMvc52.Areas.Orders.Classes
{
    public class Orders
    {
        private readonly UserTicketData User;

        public Orders(UserTicketData user)
        {
            User = user;
        }

        public async Task<DataTable> GetList(string status)
        {
            SqlData sql = new SqlData();
            List<SqlParameter> parameters = new List<SqlParameter>
            {
                new SqlParameter("@SiteId", User.SiteId),
                new SqlParameter("@Status", status ?? string.Empty)
            };
            (DataTable dt, string emsg) = await sql.GetData(
                "SELECT ORDER_ID, ORDER_DATE, STATUS FROM ORDERS WHERE SITE_ID = @SiteId AND STATUS = @Status",
                parameters);
            if (emsg != string.Empty) throw new System.Exception(RemoveErrorPrefix(emsg));
            return dt;
        }
    }
}
```

4. `Areas/Orders/Views/Orders/Index.cshtml` - page markup, `<style>` with an `orders-` class prefix, and a `<script>` that calls `App.post('Orders/Orders/GetList', { status: 'OPEN' })`.
5. Add the page to `Home.PageList(user)` in `Controllers/HomeController.cs` (menu and access).

## Database

- SQL Server: `Utils/SqlData.cs` (`System.Data.SqlClient`, built into .NET Framework 4.8 - no NuGet package), connection string `SqlDb` in `Web.config`
- Oracle: `Utils/OraData.cs` (Oracle.ManagedDataAccess), connection string `OraDb` in `Web.config`

Both return `(DataTable, emsg)` / `(DataSet, emsg)` for reads and `emsg` for `PutData` (one transaction for all statements). An empty `emsg` means success. Always pass values as parameters.

## Client helper (`Scripts/layout.js`)

- `App.post(path, data)` -> `Promise<{ ok, data, msg }>` (path relative to the application root, e.g. `'Sales/Sales/Hello'`)
- `App.open(name, area, controller, action)` - opens a page in a tab
- `App.message(text)` - shows a short message

Area pages are loaded with fetch and their `<script>` blocks are run after loading. Use a unique global name per page (`SalesJs`, `UsersJs`) and a unique id/class prefix (`sales-`, `users-`).

## NuGet packages

Kept to the minimum (19):

- MVC: Microsoft.AspNet.Mvc, Microsoft.AspNet.Razor, Microsoft.AspNet.WebPages, Microsoft.Web.Infrastructure
- JSON: Newtonsoft.Json
- Oracle: Oracle.ManagedDataAccess and the packages it requires (System.Text.Json, System.Formats.Asn1, System.Diagnostics.DiagnosticSource, System.Collections.Immutable, System.Memory and their helpers)

SQL Server uses the built-in `System.Data.SqlClient`. If you do not use Oracle, remove `Utils/OraData.cs` and the Oracle packages - only the MVC packages and Newtonsoft.Json remain.

No jQuery, Bootstrap, Web API or Entity Framework.

Views (`.cshtml`) are compiled at run time by the C# compiler built into .NET Framework 4.8 (C# 5), so no `roslyn` folder is needed. Keep view code to C# 5 syntax (no `?.`, `$"..."` or `nameof` inside `.cshtml`); the `.cs` files are compiled by Visual Studio and can use newer C#.

## License

MIT - see `LICENSE`.

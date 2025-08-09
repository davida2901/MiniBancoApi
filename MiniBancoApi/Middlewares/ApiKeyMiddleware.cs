namespace MiniBancoApi.Middlewares
{
    public class ApiKeyMiddleware
    {
        private readonly RequestDelegate _reqDelegate;
        public ApiKeyMiddleware(RequestDelegate reqDelegate) => _reqDelegate = reqDelegate;

        public async Task Invoke(HttpContext context)
        {
            if(!context.Request.Headers.TryGetValue("X-API-KEY", out var key) || key != "demo")
            {
                context.Response.StatusCode = 401;
                await context.Response.WriteAsJsonAsync(new { codigo = "API_KEY_INVALIDA", mensaje = "Clave de API inválida." });
                return;
            }
            await _reqDelegate(context);
        }
    }
}

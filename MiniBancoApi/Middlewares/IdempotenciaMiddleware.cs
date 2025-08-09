namespace MiniBancoApi.Middlewares
{
    public class IdempotenciaMiddleware
    {
        private readonly RequestDelegate _reqDelegate;

        private static readonly Dictionary<string, object> _cache = new();

        public IdempotenciaMiddleware(RequestDelegate reqDelegate) => _reqDelegate = reqDelegate;

        public async Task Invoke(HttpContext context)
        {
            if(context.Request.Headers.TryGetValue("Idempotency-Key", out var key))
            {
                if (_cache.ContainsKey(key))
                {
                    await context.Response.WriteAsJsonAsync(_cache[key]);
                    return;
                }

                var originalBody = context.Response.Body;
                using var newBody = new MemoryStream();
                context.Response.Body = newBody;

                await _reqDelegate(context);

                newBody.Seek(0, SeekOrigin.Begin);
                var response = await new StreamReader(newBody).ReadToEndAsync();
                _cache[key] = System.Text.Json.JsonSerializer.Deserialize<object>(response);

                newBody.Seek(0, SeekOrigin.Begin);
                await newBody.CopyToAsync(originalBody);
            }
            else
            {
                await _reqDelegate(context);
            }
        }
    }
}

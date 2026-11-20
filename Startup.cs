using Applet.Nat.Api.DC;
using Applet.Nat.Api.Middleware;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Logging;
using Newtonsoft.Json;
namespace Applet.Nat
{
    public class Startup
    {
        public Startup(IHostEnvironment env)
        {
            var builder = new ConfigurationBuilder()
                .SetBasePath(env.ContentRootPath)
                .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
                .AddJsonFile($"appsettings.{env.EnvironmentName}.json", reloadOnChange: true, optional: true);

            builder.AddEnvironmentVariables();
            mioConfiguration = builder.Build();
        }

        public IConfiguration mioConfiguration { get; }
        public ILoggerFactory mioLoggerFactory { get; set; }
        public void ConfigureServices(IServiceCollection services)
        {
            services.AddDbContextPool<NatContext>(options => options
                 .UseSqlServer(mioConfiguration.GetConnectionString("sqlserver"),
                     providerOptions => providerOptions.EnableRetryOnFailure().UseCompatibilityLevel(120))
                 .UseLoggerFactory(mioLoggerFactory)
            );
            services.AddControllers();

            services.AddCors(c =>
            {
                c.AddPolicy("AllowOrigin", options => options.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
            });
            services.AddSingleton<IHttpContextAccessor, HttpContextAccessor>();
            services.AddHttpClient();
            services.AddMemoryCache();
            services.AddControllers().AddNewtonsoftJson(options =>
            {
                options.SerializerSettings.NullValueHandling = NullValueHandling.Ignore;
            });
            IdentityModelEventSource.ShowPII = true;
        }

        // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env, ILoggerFactory logger)
        {
            mioLoggerFactory = logger;
            app.UseCors("AllowOrigin");
            //if (env.IsDevelopment())
            //{
            //    app.UseDeveloperExceptionPage();
            //    app.UseSwagger();
            //    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "Nat.Api v1"));
            //}
            //app.UseSwaggerUI(c => { c.SwaggerEndpoint("/swagger/v1/swagger.json", "Nat.Api V1"); });

            app.UseHttpsRedirection();

            app.UseRouting();
            app.UseAuthentication();
            app.UseAuthorization();

            app.UseHeaderValidation(mioConfiguration);

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllers();
            });
        }

    }


}


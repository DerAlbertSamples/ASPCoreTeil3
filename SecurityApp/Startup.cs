using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.CookiePolicy;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using SecurityApp.Controllers;
using SecurityApp.Security;

namespace SecurityApp
{
    public class Startup
    {
        public Startup(IWebHostEnvironment env)
        {
            var builder = new ConfigurationBuilder()
                .SetBasePath(env.ContentRootPath)
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .AddJsonFile($"appsettings.{env.EnvironmentName}.json", optional: true)
                .AddEnvironmentVariables();
            Configuration = builder.Build();
        }

        public IConfigurationRoot Configuration { get; }

        // This method gets called by the runtime. Use this method to add services to the container.
        public void ConfigureServices(IServiceCollection services)
        {
            // Add framework services.
            services.AddAuthorization(options =>
            {
                options.AddPolicy("Is16", builder =>
                {
                    builder.AddRequirements(new MinimumAgeRequirement(16));
                });
   
                options.AddPolicy("InvoiceReader", builder =>
                {
                    builder.RequireClaim("invoice", "read", "write");
                });
                options.AddPolicy("InvoiceWriter", builder =>
                {
                    builder.RequireClaim("invoice", "write");
                });

            });
            services.AddAuthentication(options =>
                {
                    options.DefaultScheme = "MyCookies";
                })
                .AddCookie("MyCookies", options =>
                {
                    options.Cookie.HttpOnly = true;
                    options.LoginPath = new PathString("/Security/Login");
                    options.AccessDeniedPath = new PathString("/Security/Nope");
                })
                .AddCookie("External", options =>
                {
                    options.Cookie.HttpOnly = true;
                })
                .AddOpenIdConnect("Google", options =>
                {
                    options.SignInScheme = "External";
                    options.Authority = "https://accounts.google.com/";
                    options.ClientId = "906661353041-3671qbksstne9jdue54j10d1n83tejjs.apps.googleusercontent.com";
                    options.ClientSecret = "GeA_0EQiOKrQ469CQmjdJ2It";
                    options.TokenValidationParameters = new TokenValidationParameters()
                    {
                        NameClaimType = "name"
                    };
                });

            services.AddLogging(builder =>
            {
                builder.AddConfiguration(Configuration.GetSection("Logging"));
                builder.AddConsole();
                builder.AddDebug();
            });

            services.AddMvc();
            services.AddScoped<IInvoiceService, InvoiceService>();
        }

        // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            if (env.EnvironmentName == "Development")
            {
                app.UseDeveloperExceptionPage();
            }
            else
            {
                app.UseExceptionHandler("/Home/Error");
            }

            app.UseStaticFiles();

            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllerRoute(
                    name: "default",
                    pattern: "{controller=Home}/{action=Index}/{id?}");
            });
        }
    }
}

namespace AspNetCoreWebAppSample;

public class Startup(IConfiguration configuration)
{
  public IConfiguration Configuration { get; } = configuration;

  // This method gets called by the runtime. Use this method to add services to the container.
  public void ConfigureServices(IServiceCollection services)
  {
    _ = services.AddSixLabCaptcha(x =>
    {
      x.DrawLines = 5;
      x.TextColor = [Color.Gray, Color.Gray];
    });

    _ = services.AddRazorPages();
  }

  // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
  public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
  {
    if (env.IsDevelopment())
    {
      _ = app.UseDeveloperExceptionPage();
    }
    else
    {
      _ = app.UseExceptionHandler("/Error");
    }

    _ = app.UseRouting();

    _ = app.UseEndpoints(endpoints =>
    {
      _ = endpoints.MapRazorPages();
      _ = endpoints.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}");
    });
  }
}


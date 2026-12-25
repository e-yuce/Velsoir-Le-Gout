FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY global.json .
COPY Project/Project.csproj Project/
RUN dotnet restore Project/Project.csproj
COPY Project/ Project/
RUN dotnet publish Project/Project.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
# The app does not run as root, and this is the only folder it writes to.
RUN mkdir -p wwwroot/uploads && chown -R $APP_UID wwwroot/uploads
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Project.dll"]

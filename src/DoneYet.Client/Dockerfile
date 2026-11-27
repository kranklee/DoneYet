# DoneYet? MVC client image. Only used by docker-compose for the local demo; the client is not deployed to AWS.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY DoneYet.Client.csproj ./
RUN dotnet restore DoneYet.Client.csproj
COPY . ./
RUN dotnet publish DoneYet.Client.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
COPY --from=build /app/publish ./
USER $APP_UID
ENTRYPOINT ["dotnet", "DoneYet.Client.dll"]

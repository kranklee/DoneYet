# DoneYet? API image (this is the image that goes to ECR and runs on ECS Fargate).
# Build from the repository root:
#   docker build --platform linux/amd64 -t doneyet-api src/DoneYet.Api
# --platform linux/amd64 matters on Apple Silicon: Fargate defaults to x86_64 and an arm64 image
# fails there with "exec format error".

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY DoneYet.Api.csproj ./
RUN dotnet restore DoneYet.Api.csproj
COPY . ./
RUN dotnet publish DoneYet.Api.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
# .NET container images listen on 8080 by default; stated here so nobody has to guess.
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
COPY --from=build /app/publish ./
USER $APP_UID
ENTRYPOINT ["dotnet", "DoneYet.Api.dll"]

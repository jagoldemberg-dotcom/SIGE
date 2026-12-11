FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
ARG PROJECT
WORKDIR /src
COPY src/ ./src/
RUN dotnet publish "src/$PROJECT/$PROJECT.csproj" -c Release -o /out
FROM mcr.microsoft.com/dotnet/aspnet:8.0
ARG PROJECT
ENV APP_DLL=$PROJECT.dll
WORKDIR /app
COPY --from=build /out .
USER app
EXPOSE 8080
ENTRYPOINT ["sh", "-c", "exec dotnet /app/$APP_DLL"]

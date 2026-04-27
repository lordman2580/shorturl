// container-app.bicep — Azure Container Apps deployment for ShortUrl.Api.
//
// Parameters control image source, sizing, and external service connection
// strings. All secrets live in Container Apps secrets (referenced by name in
// env vars via secretRef), never inline.
//
// HTTPS-only is enforced at ingress (P3-Sec-08 IaC layer). The app still
// applies UseHttpsRedirection / UseHsts as defence-in-depth (P3.6.8).
//
// Outputs the ingress FQDN — feed it into CF Workers wrangler.toml ORIGIN_URL.

targetScope = 'resourceGroup'

// ---------- Parameters ----------

@description('Container image, e.g. ghcr.io/<owner>/shorturl-api:v1.0.0')
param image string

@description('Region. Defaults to resource group location.')
param location string = resourceGroup().location

@description('Container Apps environment name')
param envName string = 'shorturl-env'

@description('Container app name')
param appName string = 'shorturl-api'

@description('Min replicas (0 = scale to zero, saves cost)')
@minValue(0)
@maxValue(10)
param minReplicas int = 0

@description('Max replicas')
@minValue(1)
@maxValue(30)
param maxReplicas int = 3

@description('Container CPU (cores)')
param cpu string = '0.5'

@description('Container memory')
param memory string = '1Gi'

@description('Registry server (e.g. ghcr.io). Empty for public images.')
param registryServer string = ''

@description('Registry username (e.g. GitHub username for ghcr.io). Empty for public images.')
param registryUsername string = ''

@secure()
@description('Registry password / PAT. Empty for public images.')
param registryPassword string = ''

@secure()
@description('Postgres connection string (Neon free tier recommended)')
param databaseConnectionString string

@secure()
@description('Redis connection string (Upstash free tier recommended)')
param redisConnectionString string

@description('JWT issuer (must match CF Workers JWT_ISSUER)')
param jwtIssuer string = 'shorturl-api'

@description('JWT audience (must match CF Workers JWT_AUDIENCE)')
param jwtAudience string = 'shorturl-web'

@secure()
@description('JWT signing key (HS256 base64). Same value as CF Workers JWT_SIGNING_KEY.')
param jwtSigningKey string

@description('Google OAuth client id')
param googleClientId string

@secure()
@description('Google OAuth client secret')
param googleClientSecret string

@secure()
@description('Shared secret for X-Gateway-Secret. Same value as CF Workers GATEWAY_SECRET. (P3-Sec-01)')
param gatewaySecret string

@secure()
@description('AES master key for EncryptedConfigurationProvider (32 bytes base64)')
param secretKey string

@description('AllowedHosts (semicolon separated). P3-Sec-03.')
param allowedHosts string = 'shorturl.example.com'

@description('CF egress IPv4 ranges (comma separated CIDR). Used by ForwardedHeaders KnownNetworks. P3-Sec-02.')
param cfIpRangesV4 string = ''

@description('CF egress IPv6 ranges (comma separated CIDR). Used by ForwardedHeaders KnownNetworks. P3-Sec-02.')
param cfIpRangesV6 string = ''

@description('Log Analytics workspace id. Empty to skip log integration.')
param logAnalyticsCustomerId string = ''

@secure()
@description('Log Analytics workspace shared key. Required if logAnalyticsCustomerId set.')
param logAnalyticsSharedKey string = ''

// ---------- Container Apps Environment ----------

resource env 'Microsoft.App/managedEnvironments@2024-03-01' = {
  name: envName
  location: location
  properties: {
    appLogsConfiguration: empty(logAnalyticsCustomerId) ? {
      destination: 'log-analytics'
    } : {
      destination: 'log-analytics'
      logAnalyticsConfiguration: {
        customerId: logAnalyticsCustomerId
        sharedKey: logAnalyticsSharedKey
      }
    }
  }
}

// ---------- Container App ----------

resource app 'Microsoft.App/containerApps@2024-03-01' = {
  name: appName
  location: location
  properties: {
    managedEnvironmentId: env.id
    configuration: {
      // Ingress: HTTPS-only at IaC layer (P3-Sec-08).
      ingress: {
        external: true
        targetPort: 8080
        transport: 'auto'
        allowInsecure: false
        traffic: [
          {
            latestRevision: true
            weight: 100
          }
        ]
      }
      // Registry auth (only set if private image).
      registries: empty(registryServer) ? [] : [
        {
          server: registryServer
          username: registryUsername
          passwordSecretRef: 'registry-password'
        }
      ]
      // Secrets — referenced via secretRef in env vars.
      secrets: concat(
        empty(registryPassword) ? [] : [
          { name: 'registry-password', value: registryPassword }
        ],
        [
          { name: 'database-connection',         value: databaseConnectionString }
          { name: 'redis-connection',            value: redisConnectionString }
          { name: 'jwt-signing-key',             value: jwtSigningKey }
          { name: 'google-client-secret',        value: googleClientSecret }
          { name: 'gateway-secret',              value: gatewaySecret }
          { name: 'shorturl-secret-key',         value: secretKey }
        ]
      )
    }
    template: {
      containers: [
        {
          name: 'api'
          image: image
          resources: {
            cpu: json(cpu)
            memory: memory
          }
          // Health probes — wired to /health/live (liveness) and /health/ready (readiness).
          // /health/* paths bypass app-level rate limiter (see [[05-RateLimit#8]]).
          probes: [
            {
              type: 'Liveness'
              httpGet: {
                path: '/health/live'
                port: 8080
              }
              initialDelaySeconds: 10
              periodSeconds: 30
              timeoutSeconds: 3
              failureThreshold: 3
            }
            {
              type: 'Readiness'
              httpGet: {
                path: '/health/ready'
                port: 8080
              }
              initialDelaySeconds: 15
              periodSeconds: 10
              timeoutSeconds: 5
              failureThreshold: 3
            }
            {
              type: 'Startup'
              httpGet: {
                path: '/health/live'
                port: 8080
              }
              initialDelaySeconds: 5
              periodSeconds: 5
              timeoutSeconds: 3
              failureThreshold: 12  // 60s startup budget (DbUp migrations)
            }
          ]
          env: [
            // Connection strings via secret reference (NEVER inline).
            { name: 'Database__ConnectionString', secretRef: 'database-connection' }
            { name: 'Redis__ConnectionString',    secretRef: 'redis-connection' }

            // Auth — secrets via secretRef, public IDs inline.
            { name: 'Auth__SigningKey',           secretRef: 'jwt-signing-key' }
            { name: 'Auth__GoogleClientSecret',   secretRef: 'google-client-secret' }
            { name: 'Auth__GatewaySecret',        secretRef: 'gateway-secret' }
            { name: 'Auth__GoogleClientId',       value: googleClientId }
            { name: 'Auth__Issuer',               value: jwtIssuer }
            { name: 'Auth__Audience',             value: jwtAudience }

            // Encrypted Configuration master key.
            { name: 'SHORTURL_SECRET_KEY',        secretRef: 'shorturl-secret-key' }

            // P3-Sec-03: AllowedHosts overlays appsettings.json.
            { name: 'AllowedHosts',               value: allowedHosts }

            // P3-Sec-02: CF IP ranges injected here (NOT in appsettings).
            { name: 'ForwardedHeaders__KnownNetworksV4', value: cfIpRangesV4 }
            { name: 'ForwardedHeaders__KnownNetworksV6', value: cfIpRangesV6 }

            // ASP.NET Core runtime.
            { name: 'ASPNETCORE_ENVIRONMENT',     value: 'Production' }
          ]
        }
      ]
      scale: {
        minReplicas: minReplicas
        maxReplicas: maxReplicas
        // HTTP-based scale rule: 1 replica per 50 concurrent requests.
        rules: [
          {
            name: 'http-concurrency'
            http: {
              metadata: {
                concurrentRequests: '50'
              }
            }
          }
        ]
      }
    }
  }
}

// ---------- Outputs ----------

@description('Origin FQDN — paste into CF Workers wrangler.toml ORIGIN_URL.')
output originFqdn string = app.properties.configuration.ingress.fqdn

@description('Origin URL with scheme — convenience for ORIGIN_URL.')
output originUrl string = 'https://${app.properties.configuration.ingress.fqdn}'

@description('Container Apps environment id — for adding more apps later.')
output environmentId string = env.id

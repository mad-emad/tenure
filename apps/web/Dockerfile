# The web image (docs/spec/08-self-hosting.md section 2.2). It reads no build argument and no
# NEXT_PUBLIC_* variable, so one image runs at any address (HOST-22, HOST-23). Build from the
# repository root:
#   docker build -f apps/web/Dockerfile .

FROM node:26.14.0-alpine3.24@sha256:0b8e30cad39525bc7475b098af04fae90f37a981945a51bc129288087ec9129f AS deps
WORKDIR /app
# Node.js ships no Corepack, so pnpm is installed at the version the root package.json names.
COPY package.json pnpm-workspace.yaml pnpm-lock.yaml ./
RUN npm install -g "pnpm@$(node -p "require('./package.json').packageManager.split('@')[1]")"
COPY apps/web/package.json apps/web/
# No lifecycle scripts: the root `prepare` installs Git hooks, which an image has no use for.
RUN pnpm install --frozen-lockfile --ignore-scripts --filter web...

FROM deps AS build
ENV NEXT_TELEMETRY_DISABLED=1
# Includes the committed generated client in src/lib/api/generated/.
COPY apps/web/ apps/web/
RUN pnpm --filter web build && mkdir -p apps/web/public

FROM node:26.14.0-alpine3.24@sha256:0b8e30cad39525bc7475b098af04fae90f37a981945a51bc129288087ec9129f AS runtime
ENV NODE_ENV=production \
    HOSTNAME=0.0.0.0 \
    PORT=3000 \
    NEXT_TELEMETRY_DISABLED=1
WORKDIR /app
# The standalone folder mirrors the workspace, so the server is apps/web/server.js (HOST-20).
COPY --from=build /app/apps/web/.next/standalone ./
COPY --from=build /app/apps/web/.next/static ./apps/web/.next/static
COPY --from=build /app/apps/web/public ./apps/web/public
EXPOSE 3000
USER node
CMD ["node", "apps/web/server.js"]

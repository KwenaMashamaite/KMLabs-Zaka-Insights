FROM node:24-alpine AS dependencies
WORKDIR /src
COPY package.json package-lock.json ./
RUN npm ci

FROM dependencies AS development
EXPOSE 5173
CMD ["npm", "start", "--", "--host", "0.0.0.0"]

FROM dependencies AS build
COPY . ./
RUN npm run build

FROM nginx:1.29-alpine AS final
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /src/dist /usr/share/nginx/html
EXPOSE 80

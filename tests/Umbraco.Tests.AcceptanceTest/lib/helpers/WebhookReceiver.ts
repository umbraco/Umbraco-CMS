import {randomUUID} from "crypto";
import {createServer} from "http";
import {AddressInfo} from "net";

export interface ReceivedWebhookRequest {
  method: string;
  url: string;
  content: string;
  headers: NodeJS.Dict<string[]>;
}

export class WebhookReceiver {
  private static url: Promise<string> | undefined;
  private static readonly requests = new Map<string, ReceivedWebhookRequest[]>();

  static start(): Promise<string> {
    WebhookReceiver.url ??= new Promise((resolve, reject) => {
      const server = createServer((request, response) => {
        const chunks: Buffer[] = [];
        request.on('error', () => response.destroy());
        request.on('data', (chunk) => chunks.push(chunk));
        request.on('end', () => {
          const token = (request.url ?? '').split(/[/?]/)[1];
          const requests = WebhookReceiver.requests.get(token) ?? [];
          requests.push({
            method: request.method ?? '',
            url: request.url ?? '',
            content: Buffer.concat(chunks).toString('utf8'),
            headers: request.headersDistinct,
          });
          WebhookReceiver.requests.set(token, requests);
          response.writeHead(200).end();
        });
      });
      server.once('error', (error) => {
        WebhookReceiver.url = undefined;
        reject(error);
      });
      server.listen(0, '127.0.0.1', () => {
        server.unref();
        resolve(`http://127.0.0.1:${(server.address() as AddressInfo).port}/`);
      });
    });
    return WebhookReceiver.url;
  }

  static createToken(): string {
    const token = randomUUID();
    WebhookReceiver.requests.set(token, []);
    return token;
  }

  static hasToken(token: string): boolean {
    return WebhookReceiver.requests.has(token);
  }

  static getRequests(token: string): ReceivedWebhookRequest[] {
    return [...(WebhookReceiver.requests.get(token) ?? [])];
  }
}

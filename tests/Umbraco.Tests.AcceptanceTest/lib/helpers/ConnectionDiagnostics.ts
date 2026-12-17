import {APIRequestContext} from '@playwright/test';
import * as dns from 'dns';
import * as https from 'https';
import * as net from 'net';

// TODO: remove this file once the cause of the "socket hang up" errors on the Windows agents is found.
export class ConnectionDiagnostics {
  private static readonly statusPath = '/umbraco/management/api/v1/server/status';
  private static readonly probeTimeout = 5000;

  static async log(baseUrl: string, failedCall: string, startedAt: number, error: unknown, request: APIRequestContext) {
    try {
      const failedAt = Date.now();
      this.write(`${failedCall} started ${new Date(startedAt).toISOString()}, failed after ${failedAt - startedAt} ms in worker ${process.pid} (up ${Math.round(process.uptime())} s): ${(error as Error)?.message?.split('\n')[0]}`);
      const url = new URL(baseUrl);
      const port = Number(url.port) || 443;
      await Promise.all([
        this.resolve(url.hostname).then((result) => this.write(`resolved ${url.hostname}: ${result}`)),
        this.getWithPlaywright(request, baseUrl).then((result) => this.write(`playwright request: ${result}`)),
        ...['127.0.0.1', '::1'].flatMap((address) => [
          this.connect(address, port).then((result) => this.write(`tcp ${address}:${port}: ${result}`)),
          this.get(address, port, url.hostname).then((result) => this.write(`https ${address}:${port}: ${result}`)),
        ]),
      ]);
    } catch (diagnosticsError) {
      this.write(`diagnostics failed: ${(diagnosticsError as Error)?.message}`);
    }
  }

  private static write(line: string) {
    console.log(`[connection-diagnostics] ${line}`);
  }

  private static async resolve(hostname: string) {
    try {
      const addresses = await dns.promises.lookup(hostname, {all: true});
      return addresses.map((address) => address.address).join(', ');
    } catch (error) {
      return `failed (${(error as Error).message})`;
    }
  }

  private static async getWithPlaywright(request: APIRequestContext, baseUrl: string) {
    const started = Date.now();
    try {
      const response = await request.get(baseUrl + this.statusPath, {ignoreHTTPSErrors: true, timeout: this.probeTimeout});
      return `status ${response.status()} after ${Date.now() - started} ms`;
    } catch (error) {
      return `failed (${(error as Error).message.split('\n')[0]}) after ${Date.now() - started} ms`;
    }
  }

  private static connect(address: string, port: number) {
    const started = Date.now();
    return new Promise<string>((resolve) => {
      const socket = net.connect({host: address, port, timeout: this.probeTimeout});
      const finish = (result: string) => {
        socket.destroy();
        resolve(`${result} after ${Date.now() - started} ms`);
      };
      socket.once('connect', () => finish('connected'));
      socket.once('timeout', () => finish('timed out'));
      socket.once('error', (error: NodeJS.ErrnoException) => finish(`failed (${error.code ?? error.message})`));
    });
  }

  private static get(address: string, port: number, hostname: string) {
    const started = Date.now();
    return new Promise<string>((resolve) => {
      const finish = (result: string) => resolve(`${result} after ${Date.now() - started} ms`);
      const request = https.get({
        host: address,
        port,
        path: this.statusPath,
        servername: hostname,
        headers: {Host: `${hostname}:${port}`},
        rejectUnauthorized: false,
        agent: false,
        timeout: this.probeTimeout,
      }, (response) => {
        response.once('error', () => {});
        response.resume();
        finish(`status ${response.statusCode}`);
      });
      request.once('timeout', () => request.destroy(new Error('timed out')));
      request.once('error', (error: NodeJS.ErrnoException) => finish(`failed (${error.code ?? error.message})`));
    });
  }
}

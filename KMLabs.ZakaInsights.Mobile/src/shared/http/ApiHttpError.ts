export class ApiHttpError extends Error {
  public readonly statusCode: number;

  public constructor(message: string, statusCode: number) {
    super(message);
    this.name = 'ApiHttpError';
    this.statusCode = statusCode;
  }
}

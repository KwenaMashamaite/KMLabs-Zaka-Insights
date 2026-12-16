import { SaveSplitChildRequest } from './SaveSplitChildRequest';

export interface SaveSplitRequest {
  expectUnsplit?: boolean;
  children: SaveSplitChildRequest[];
}

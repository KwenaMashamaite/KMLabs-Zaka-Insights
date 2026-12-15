import { useCallback, useEffect, useRef, useState } from 'react';
import { AccessibilityInfo, findNodeHandle, View } from 'react-native';
import { TransactionRecord } from '../models/TransactionApiTypes';
import { ledgerRowKey } from './transactionLedgerPresentation';

export function useTransactionActionSheet() {
  const [transaction, setTransaction] = useState<TransactionRecord | null>(null);
  const rows = useRef(new Map<string, View>());
  const openingRow = useRef<string | null>(null);
  const focusTimer = useRef<ReturnType<typeof setTimeout> | null>(null);

  useEffect(() => () => {
    if (focusTimer.current) {
      clearTimeout(focusTimer.current);
    }
  }, []);

  const registerRow = useCallback((key: string, row: View | null) => {
    if (row) {
      rows.current.set(key, row);
    } else {
      rows.current.delete(key);
    }
  }, []);

  const open = useCallback((item: TransactionRecord) => {
    if (focusTimer.current) {
      clearTimeout(focusTimer.current);
    }
    openingRow.current = ledgerRowKey(item);
    setTransaction(item);
  }, []);

  const close = useCallback((restoreFocus = true) => {
    setTransaction(null);
    if (!restoreFocus) {
      return;
    }
    const key = openingRow.current;
    focusTimer.current = setTimeout(() => {
      const row = key ? rows.current.get(key) : undefined;
      const handle = row ? findNodeHandle(row) : null;
      if (handle != null) {
        AccessibilityInfo.setAccessibilityFocus(handle);
      }
    }, 350);
  }, []);

  return { transaction, registerRow, open, close };
}
import { useWorkspacePosition } from '../../../application/navigation/useWorkspacePosition';
import { useFocusEffect, useIsFocused } from '@react-navigation/native';
import { useCallback, useEffect, useRef, useState } from 'react';
import { AccessibilityInfo, findNodeHandle, View } from 'react-native';
import { TransactionRecord } from '../models/TransactionApiTypes';
import { ledgerRowKey } from './transactionLedgerPresentation';

export function useTransactionActionSheet(availableRecords: readonly TransactionRecord[]) {
  const [rowKey, rememberRow] = useWorkspacePosition<string | null>('actionMenuRow', null);
  const [transaction, setTransaction] = useState<TransactionRecord | null>(null);
  const [suspended, setSuspended] = useState(false);
  const focused = useIsFocused();
  const actionActive = useRef(rowKey !== null && !focused);

  // Preserve the mounted menu (including a selected split line) while its action route
  // owns focus. Returning from that route makes the same menu the visible parent again.
  const resume = useCallback(() => {
    actionActive.current = false;
    setSuspended(false);
  }, []);
  useFocusEffect(resume);
  const rows = useRef(new Map<string, View>());
  const openingRow = useRef<string | null>(rowKey);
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
    resume();
    openingRow.current = ledgerRowKey(item);
    rememberRow(openingRow.current);
    setTransaction(item);
  }, [rememberRow, resume]);

  const close = useCallback((restoreFocus = true) => {
    resume();
    setTransaction(null);
    rememberRow(null);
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
  }, [rememberRow, resume]);

  const launch = useCallback((navigate: () => void) => {
    if (!focused || actionActive.current) return;
    actionActive.current = true;
    setSuspended(true);
    navigate();
  }, [focused]);

  // Existing save notifications are emitted before navigation returns. Keep the
  // established post-save destination instead of showing a stale menu.
  const finishAction = useCallback(() => {
    if (actionActive.current) close(false);
  }, [close]);

  // The restored menu needs the exact record from a fresh, authenticated list load.
  const selected = transaction ?? (rowKey === null ? null
    : availableRecords.find((record) => ledgerRowKey(record) === rowKey) ?? null);
  return { transaction: selected, visible: focused && !suspended, registerRow, open, close, launch, finishAction };
}
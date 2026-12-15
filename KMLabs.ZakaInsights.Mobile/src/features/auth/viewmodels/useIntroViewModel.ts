import { useCallback, useEffect, useRef, useState } from 'react';
import { NativeScrollEvent, NativeSyntheticEvent, ScrollView, useWindowDimensions } from 'react-native';
import { IntroDestination } from '../models/AuthNavigation';
import { introPageAtOffset, introSlides } from '../models/introSlides';
import { completeIntro, IntroExit } from '../services/introPreference';
import { introPreferenceStore } from '../services/IntroPreferenceStore';

export function useIntroViewModel(destination: IntroDestination, onExit: (destination: IntroDestination) => void) {
  const { width: windowWidth, height } = useWindowDimensions();
  const [width, setWidth] = useState(windowWidth);
  const [page, setPage] = useState(0);
  const [isSaving, setIsSaving] = useState(false);
  const [error, setError] = useState<string>();
  const scrollRef = useRef<ScrollView>(null);
  const pageRef = useRef(0);
  const targetRef = useRef<number | null>(null);
  const savingRef = useRef(false);

  useEffect(() => {
    targetRef.current = null;
    scrollRef.current?.scrollTo({ x: pageRef.current * width, animated: false });
  }, [width]);

  const updatePage = useCallback((next: number) => {
    pageRef.current = next;
    setPage(next);
  }, []);

  const goToPage = useCallback((requested: number) => {
    const next = Math.max(0, Math.min(introSlides.length - 1, requested));
    if (next === pageRef.current) {
      return;
    }

    targetRef.current = next;
    updatePage(next);
    scrollRef.current?.scrollTo({ x: next * width, animated: true });
  }, [updatePage, width]);

  const onScroll = useCallback((event: NativeSyntheticEvent<NativeScrollEvent>) => {
    const offset = event.nativeEvent.contentOffset.x;
    if (targetRef.current !== null) {
      if (Math.abs(offset - targetRef.current * width) < 2) {
        targetRef.current = null;
      } else {
        return;
      }
    }

    const next = introPageAtOffset(offset, width);
    if (next !== pageRef.current) {
      updatePage(next);
    }
  }, [updatePage, width]);

  const onScrollBeginDrag = useCallback(() => {
    targetRef.current = null;
  }, []);

  const finish = useCallback(async (exit: IntroExit) => {
    if (savingRef.current) {
      return;
    }

    savingRef.current = true;
    setIsSaving(true);
    setError(undefined);

    try {
      const next = await completeIntro(() => introPreferenceStore.markSeen(), destination, exit);
      onExit(next);
    } catch {
      setError('Your walkthrough preference couldn’t be saved. Try again.');
    } finally {
      savingRef.current = false;
      setIsSaving(false);
    }
  }, [destination, onExit]);

  return {
    width,
    height,
    setWidth,
    page,
    isSaving,
    error,
    scrollRef,
    goToPage,
    onScroll,
    onScrollBeginDrag,
    finish,
  };
}

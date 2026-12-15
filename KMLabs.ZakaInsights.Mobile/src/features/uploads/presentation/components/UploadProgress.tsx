import { useEffect, useRef } from 'react';
import { Animated, Easing, Text, View } from 'react-native';
import { useReducedMotion } from '../../../../shared/motion/useReducedMotion';
import { UploadMode } from '../../models/UploadApiTypes';
import { UploadStyles } from '../uploadStyles';

export function UploadProgress({ mode, styles }: { mode: UploadMode; styles: UploadStyles }) {
  const title = mode === 'statements' ? 'Uploading statements' : mode === 'transactions' ? 'Uploading transactions' : 'Uploading payslip';
  const progress = useRef(new Animated.Value(0)).current;
  const reduced = useReducedMotion();

  useEffect(() => {
    if (reduced) {
      progress.setValue(0);
      return;
    }
    const animation = Animated.loop(Animated.timing(progress, {
      duration: 1100,
      easing: Easing.inOut(Easing.ease),
      toValue: 1,
      useNativeDriver: true,
    }));

    animation.start();
    return () => animation.stop();
  }, [progress, reduced]);

  const translateX = progress.interpolate({ inputRange: [0, 1], outputRange: [-180, 340] });
  return <View style={styles.progressCard}><View style={styles.progressHeader}><Text style={styles.progressTitle}>{title}</Text><Text style={styles.progressCopy}>Processing securely…</Text></View><View style={styles.progressTrack}><Animated.View style={[styles.progressFill, { transform: [{ translateX: reduced ? 0 : translateX }] }]} /></View></View>;
}

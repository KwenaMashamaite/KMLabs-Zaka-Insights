import { useEffect, useMemo, useRef } from 'react';
import { Animated } from 'react-native';
import { pulseCurve, pulseMotion } from './pulseMotion';
import { useReducedMotion } from './useReducedMotion';

export function usePulseOpacity() {
  const reduced = useReducedMotion();
  const phase = useRef(new Animated.Value(0)).current;
  const opacity = useMemo(() => phase.interpolate({
    inputRange: [0, 1],
    outputRange: [pulseMotion.minimumOpacity, pulseMotion.maximumOpacity],
  }), [phase]);

  useEffect(() => {
    if (reduced) {
      phase.setValue((pulseMotion.reducedOpacity - pulseMotion.minimumOpacity)
        / (pulseMotion.maximumOpacity - pulseMotion.minimumOpacity));
      return;
    }

    phase.setValue(0);
    const animation = Animated.loop(Animated.timing(phase, {
      toValue: 1,
      duration: pulseMotion.halfDuration * 2,
      easing: pulseCurve,
      useNativeDriver: true,
    }));
    animation.start();
    return () => {
      animation.stop();
      phase.stopAnimation();
    };
  }, [phase, reduced]);

  return opacity;
}
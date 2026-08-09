import { Path, Svg } from 'react-native-svg';
import { UploadStyles } from '../uploadStyles';

export function UploadGlyph({ styles, size = 21 }: { styles: UploadStyles; size?: number }) {
  return <Svg height={size} width={size} viewBox="0 0 24 24" fill="none" stroke="#050505" strokeLinecap="round" strokeLinejoin="round" strokeWidth={1.8}><Path d="M12 16V5m0 0L8 9m4-4 4 4" /><Path d="M5 14v4a2 2 0 0 0 2 2h10a2 2 0 0 0 2-2v-4" /></Svg>;
}

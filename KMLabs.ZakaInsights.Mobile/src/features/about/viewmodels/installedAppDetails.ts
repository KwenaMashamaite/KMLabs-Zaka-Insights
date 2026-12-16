interface NativeAppRecord {
  applicationId?: string | null;
  applicationName?: string | null;
  nativeApplicationVersion?: string | null;
  nativeBuildVersion?: string | null;
}

export function installedAppDetails(native: NativeAppRecord, expected: { id?: string; name: string }) {
  const ownBuild = expected.id ? native.applicationId === expected.id
    : Boolean(native.applicationId) && native.applicationName === expected.name;
  return {
    version: ownBuild ? native.nativeApplicationVersion?.trim() || undefined : undefined,
    build: ownBuild ? native.nativeBuildVersion?.trim() || undefined : undefined,
  };
}

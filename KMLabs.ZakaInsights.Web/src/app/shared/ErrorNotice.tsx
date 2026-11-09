export function ErrorNotice({ message }: { readonly message: string }) {
  return (
    <div className="notice notice-error" role="alert">
      {message}
    </div>
  );
}

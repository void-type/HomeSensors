// Keeps a slow, older response from overwriting a newer one when the same load runs repeatedly.
// Call the returned function before sending a request, then check the result it gives back after awaiting.
//
//   const beginLoad = useLatestRequest();
//   const isLatest = beginLoad();
//   const response = await api().getThing();
//   if (!isLatest()) return;
export default function useLatestRequest() {
  let latestId = 0;

  return function beginRequest() {
    latestId += 1;
    const id = latestId;

    return () => id === latestId;
  };
}

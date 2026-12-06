export type ResultRecord = Record<string, unknown>;

function isRecord(value: unknown): value is ResultRecord {
  return value !== null && typeof value === "object" && !Array.isArray(value);
}

export function resultRows(result: unknown): ResultRecord[][] {
  if (!isRecord(result) || result.isError === true) return [];
  const content = result.content;
  if (!Array.isArray(content)) return [];

  return content.flatMap((block: unknown) => {
    if (
      !isRecord(block) ||
      block.type !== "text" ||
      typeof block.text !== "string"
    ) {
      return [];
    }

    let data: unknown;
    try {
      data = JSON.parse(block.text);
    } catch {
      return [];
    }
    const items =
      isRecord(data) && Array.isArray(data.items) ? data.items : data;
    if (Array.isArray(items)) {
      return items.every(isRecord) ? [items] : [];
    }
    return isRecord(items) ? [[items]] : [];
  });
}

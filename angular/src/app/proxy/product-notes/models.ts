export interface ProductNoteDto {
  productId?: string;
  text?: string | null;
  lastModificationTime?: string | null;
}

export interface UpdateProductNoteDto {
  text?: string | null;
}
